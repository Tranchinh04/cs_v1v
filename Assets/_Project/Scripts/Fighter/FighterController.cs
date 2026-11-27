using System;
using UnityEngine;
using FightingGame3D.Combat;
using FightingGame3D.Core;
using FightingGame3D.Data;

namespace FightingGame3D.Fighter
{
    public enum FighterState
    {
        Idle,
        Move,
        Jump,
        Block,
        Attack,
        Hitstun,
        Blockstun,
        Knockdown,
        KO
    }

    /// <summary>
    /// Bộ điều khiển trung tâm của đấu sĩ 3D chạy trên mặt phẳng 2.5D (khóa Z = 0, chuẩn 60Hz FixedUpdate).
    /// Quản lý State Machine, 3 chiêu thức (Cooldown), Hitbox/Pushbox, Stun, Cancel Combo và Animation.
    /// </summary>
    [RequireComponent(typeof(FighterInput))]
    public class FighterController : MonoBehaviour
    {
        [Header("Dữ liệu nhân vật")]
        [SerializeField] private CharacterDataSO characterData;

        [Header("Tham chiếu nội bộ")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Animator animator;
        [SerializeField] private AudioSource audioSource;

        [Header("Va chạm & Sàn đấu")]
        [SerializeField] private LayerMask hurtboxLayer = ~0;
        [SerializeField] private float pushboxRadius = 0.65f;
        [SerializeField] private float groundY = 0f;
        [SerializeField] private float frictionDeceleration = 22f;
        [SerializeField] private int knockdownFrames = 42;
        [SerializeField] private int wakeupInvulnFrames = 12;

        // Trạng thái công khai cho UI / MatchManager đọc
        public CharacterDataSO Data => characterData;
        public string DisplayName => characterData != null ? characterData.characterName : gameObject.name;
        public FighterState CurrentState { get; private set; } = FighterState.Idle;
        public int CurrentHealth { get; private set; }
        public int MaxHealth => characterData != null ? characterData.maxHealth : 100;
        public float HealthNormalized => MaxHealth > 0 ? (float)CurrentHealth / MaxHealth : 0f;
        public int FacingDirection { get; private set; } = 1; // +1: nhìn sang phải, -1: nhìn sang trái
        public bool IsGrounded => transform.position.y <= groundY + 0.001f && _velocity.y <= 0f;

        // Sự kiện phát ra cho HUD
        public event Action<int, int> OnHealthChanged;
        public event Action<MoveSlot, float, float> OnCooldownUpdated; // slot, remaining, total
        public event Action<int> OnComboHitTaken; // số hit bị trúng liên tiếp
        public event Action<FighterController> OnKO;

        private FighterInput _input;
        private FighterController _opponent;
        private float _stageMinX = -8f;
        private float _stageMaxX = 8f;
        private bool _controlEnabled = true;

        // Vật lý tự quản lý (tất định 60Hz, không bị kẹt góc như Rigidbody)
        private Vector2 _velocity;
        private int _stateFrame;
        private int _stunFramesRemaining;
        private int _invulnFramesRemaining;
        private int _comboReceivedCount;

        // Quản lý tấn công hiện tại
        private MoveDataSO _activeMove;
        private bool _moveHasHit;
        private bool _projectileSpawned;
        private readonly float[] _cooldownsRemaining = new float[3];

        // Hiệu ứng rung nhẹ khi Hitstop & Chế độ Training
        private Vector3 _visualDefaultLocalPos;
        private bool _shakeDuringHitstop;
        private bool _isTrainingMode;
        private float _trainingHealTimer;
        private GameObject _spawnedModelInstance;

        private void Awake()
        {
            _input = GetComponent<FighterInput>();
            if (visualRoot != null) _visualDefaultLocalPos = visualRoot.localPosition;
            ApplyCharacterData();
        }

        private void OnEnable()
        {
            if (HitstopManager.Instance != null)
                HitstopManager.Instance.OnFreezeStateChanged += HandleHitstopChanged;
        }

        private void OnDisable()
        {
            if (HitstopManager.Instance != null)
                HitstopManager.Instance.OnFreezeStateChanged -= HandleHitstopChanged;
        }

        private void Start()
        {
            if (HitstopManager.Instance != null)
            {
                HitstopManager.Instance.OnFreezeStateChanged -= HandleHitstopChanged;
                HitstopManager.Instance.OnFreezeStateChanged += HandleHitstopChanged;
            }
        }

        public void ApplyCharacterData(CharacterDataSO newData = null)
        {
            if (newData != null) characterData = newData;
            if (characterData == null) return;

            CurrentHealth = characterData.maxHealth;

            // Nếu nhân vật có gắn modelPrefab 3D riêng, tự động thay thế model bên trong VisualRoot
            if (characterData.modelPrefab != null && visualRoot != null)
            {
                if (_spawnedModelInstance != null)
                {
                    Destroy(_spawnedModelInstance);
                }
                else
                {
                    // Ẩn các mesh placeholder (Capsule Greybox) nếu đã có model 3D thật
                    for (int i = 0; i < visualRoot.childCount; i++)
                    {
                        visualRoot.GetChild(i).gameObject.SetActive(false);
                    }
                }

                _spawnedModelInstance = Instantiate(characterData.modelPrefab, visualRoot);
                _spawnedModelInstance.transform.localPosition = Vector3.zero;
                _spawnedModelInstance.transform.localRotation = Quaternion.identity;

                Animator modelAnim = _spawnedModelInstance.GetComponentInChildren<Animator>();
                if (modelAnim != null)
                {
                    animator = modelAnim;
                    animator.applyRootMotion = false;
                }
            }

            if (animator != null && characterData.animatorOverride != null)
            {
                animator.runtimeAnimatorController = characterData.animatorOverride;
            }

            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }

        public void SetTrainingMode(bool enabled)
        {
            _isTrainingMode = enabled;
            _trainingHealTimer = 0f;
        }

        public void SetupMatchContext(FighterController opponent, float minX, float maxX)
        {
            _opponent = opponent;
            _stageMinX = minX;
            _stageMaxX = maxX;
        }

        public void SetControlEnabled(bool enabled)
        {
            _controlEnabled = enabled;
            if (!enabled)
            {
                _input.ClearBuffers();
                if (CurrentState == FighterState.Move || CurrentState == FighterState.Block)
                {
                    ChangeState(FighterState.Idle);
                }
            }
        }

        public void ResetForNewRound(Vector3 spawnPos, int facingDir)
        {
            transform.position = new Vector3(spawnPos.x, groundY, 0f);
            _velocity = Vector2.zero;
            FacingDirection = facingDir >= 0 ? 1 : -1;
            ApplyVisualFacing();

            CurrentHealth = MaxHealth;
            _activeMove = null;
            _moveHasHit = false;
            _projectileSpawned = false;
            _stunFramesRemaining = 0;
            _invulnFramesRemaining = 0;
            _comboReceivedCount = 0;
            _shakeDuringHitstop = false;

            for (int i = 0; i < _cooldownsRemaining.Length; i++)
            {
                _cooldownsRemaining[i] = 0f;
                EmitCooldown((MoveSlot)i);
            }

            _input.ClearBuffers();
            ChangeState(FighterState.Idle);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }

        public float GetCooldownRemaining(MoveSlot slot) => _cooldownsRemaining[(int)slot];

        public bool IsSkillReady(MoveSlot slot)
        {
            if (characterData == null) return false;
            MoveDataSO move = characterData.GetMove(slot);
            return move != null && _cooldownsRemaining[(int)slot] <= 0f;
        }

        private void HandleHitstopChanged(bool isFrozen)
        {
            if (animator != null)
            {
                animator.speed = isFrozen ? 0f : 1f;
            }

            if (!isFrozen && visualRoot != null)
            {
                visualRoot.localPosition = _visualDefaultLocalPos;
                _shakeDuringHitstop = false;
            }
        }

        private void Update()
        {
            // Rung nhẹ model của người bị trúng đòn trong lúc Hitstop tạo cảm giác lực tác động
            if (_shakeDuringHitstop && visualRoot != null && HitstopManager.Instance != null && HitstopManager.Instance.IsFrozen)
            {
                float jitterX = UnityEngine.Random.Range(-0.07f, 0.07f);
                visualRoot.localPosition = _visualDefaultLocalPos + new Vector3(jitterX, 0f, 0f);
            }
        }

        private void FixedUpdate()
        {
            if (HitstopManager.Instance != null && HitstopManager.Instance.IsFrozen)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            TickCooldowns(dt);
            TickTrainingAutoHeal(dt);

            if (_invulnFramesRemaining > 0) _invulnFramesRemaining--;

            UpdateStateMachine(dt);
            ApplyPhysicsAndBounds(dt);
            ResolvePushboxWithOpponent();

            _input.TickBuffer();
        }

        private void TickCooldowns(float dt)
        {
            for (int i = 0; i < _cooldownsRemaining.Length; i++)
            {
                if (_cooldownsRemaining[i] <= 0f) continue;
                _cooldownsRemaining[i] = Mathf.Max(0f, _cooldownsRemaining[i] - dt);
                EmitCooldown((MoveSlot)i);
            }
        }

        private void TickTrainingAutoHeal(float dt)
        {
            if (!_isTrainingMode || CurrentHealth >= MaxHealth) return;

            bool isRecoverable = CurrentState == FighterState.Idle || CurrentState == FighterState.Move;
            if (!isRecoverable)
            {
                _trainingHealTimer = 0f;
                return;
            }

            _trainingHealTimer += dt;
            if (_trainingHealTimer >= 2.0f)
            {
                CurrentHealth = MaxHealth;
                _trainingHealTimer = 0f;
                OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
            }
        }

        private void EmitCooldown(MoveSlot slot)
        {
            MoveDataSO move = characterData != null ? characterData.GetMove(slot) : null;
            float total = move != null ? move.cooldownSeconds : 0f;
            OnCooldownUpdated?.Invoke(slot, _cooldownsRemaining[(int)slot], total);
        }

        private void UpdateStateMachine(float dt)
        {
            _stateFrame++;

            switch (CurrentState)
            {
                case FighterState.Idle:
                    UpdateFacingTowardOpponent();
                    _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, frictionDeceleration * dt);
                    if (_controlEnabled) HandleNeutralTransitions();
                    break;

                case FighterState.Move:
                    UpdateFacingTowardOpponent();
                    if (!_controlEnabled)
                    {
                        ChangeState(FighterState.Idle);
                        break;
                    }
                    if (HandleNeutralTransitions(skipMoveCheck: true)) break;

                    float h = _input.Horizontal;
                    if (Mathf.Abs(h) < 0.1f)
                    {
                        ChangeState(FighterState.Idle);
                    }
                    else
                    {
                        bool movingForward = Mathf.Sign(h) == FacingDirection;
                        float forwardSpd = characterData != null ? characterData.forwardWalkSpeed : 6f;
                        float backSpd = characterData != null ? characterData.backWalkSpeed : 4.5f;
                        float speed = movingForward ? forwardSpd : backSpd;
                        _velocity.x = Mathf.Sign(h) * speed;
                        SetAnimatorFloat("MoveDir", movingForward ? 1f : -1f);
                    }
                    break;

                case FighterState.Jump:
                    if (IsGrounded && _stateFrame > 2)
                    {
                        _velocity.x = 0f;
                        ChangeState(FighterState.Idle);
                    }
                    break;

                case FighterState.Block:
                    UpdateFacingTowardOpponent();
                    _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, frictionDeceleration * dt);
                    if (!_controlEnabled || !IsTryingToBlock())
                    {
                        ChangeState(FighterState.Idle);
                    }
                    break;

                case FighterState.Attack:
                    UpdateAttackState(dt);
                    break;

                case FighterState.Hitstun:
                    _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, frictionDeceleration * dt);
                    _stunFramesRemaining--;
                    if (_stunFramesRemaining <= 0 && IsGrounded)
                    {
                        _comboReceivedCount = 0;
                        ChangeState(FighterState.Idle);
                    }
                    break;

                case FighterState.Blockstun:
                    _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, frictionDeceleration * dt);
                    _stunFramesRemaining--;
                    if (_stunFramesRemaining <= 0)
                    {
                        ChangeState(IsTryingToBlock() && _controlEnabled ? FighterState.Block : FighterState.Idle);
                    }
                    break;

                case FighterState.Knockdown:
                    _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, frictionDeceleration * dt);
                    if (IsGrounded && _stateFrame >= knockdownFrames)
                    {
                        _invulnFramesRemaining = wakeupInvulnFrames;
                        _comboReceivedCount = 0;
                        ChangeState(FighterState.Idle);
                    }
                    break;

                case FighterState.KO:
                    _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, frictionDeceleration * dt);
                    break;
            }
        }

        private bool HandleNeutralTransitions(bool skipMoveCheck = false)
        {
            // 1. Ưu tiên kiểm tra bấm 3 Chiêu
            if (_input.TryConsumeAttack(out MoveSlot requestedSlot))
            {
                if (TryStartMove(requestedSlot)) return true;
            }

            // 2. Kiểm tra Đỡ đòn
            if (IsTryingToBlock())
            {
                ChangeState(FighterState.Block);
                return true;
            }

            // 3. Kiểm tra Nhảy
            if (IsGrounded && _input.ConsumeJump())
            {
                _velocity.y = characterData != null ? characterData.jumpForce : 13.5f;
                ChangeState(FighterState.Jump);
                return true;
            }

            // 4. Kiểm tra Di chuyển
            if (!skipMoveCheck && Mathf.Abs(_input.Horizontal) > 0.1f)
            {
                ChangeState(FighterState.Move);
                return true;
            }

            return false;
        }

        private bool TryStartMove(MoveSlot slot)
        {
            if (characterData == null) return false;
            MoveDataSO move = characterData.GetMove(slot);
            if (move == null) return false;
            if (_cooldownsRemaining[(int)slot] > 0f) return false;

            _activeMove = move;
            _moveHasHit = false;
            _projectileSpawned = false;

            if (move.cooldownSeconds > 0f)
            {
                _cooldownsRemaining[(int)slot] = move.cooldownSeconds;
                EmitCooldown(slot);
            }

            UpdateFacingTowardOpponent();
            _velocity.x = FacingDirection * move.forwardLungeSpeed;

            ChangeState(FighterState.Attack);
            PlayAnimatorState(move.animatorStateName);
            PlaySfx(move.swingSfx);
            return true;
        }

        private void UpdateAttackState(float dt)
        {
            if (_activeMove == null)
            {
                ChangeState(FighterState.Idle);
                return;
            }

            // Giảm dần lực lao tới trong khi ra đòn
            _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, frictionDeceleration * dt);

            int startupEnd = _activeMove.startupFrames;
            int activeEnd = _activeMove.startupFrames + _activeMove.activeFrames;

            // Giai đoạn Active: kiểm tra Hitbox hoặc bắn Projectile
            if (_stateFrame >= startupEnd && _stateFrame < activeEnd)
            {
                if (_activeMove.projectilePrefab != null)
                {
                    if (!_projectileSpawned)
                    {
                        SpawnProjectile(_activeMove);
                        _projectileSpawned = true;
                    }
                }
                else if (!_moveHasHit)
                {
                    CheckMeleeHitbox(_activeMove);
                }
            }

            // Cơ chế Cancel Combo: Chiêu 1 đánh trúng có thể nối thẳng sang Chiêu 2 hoặc Chiêu 3
            if (_moveHasHit && _activeMove.canCancelOnHit && _controlEnabled)
            {
                if (_input.TryConsumeCancelAttack(out MoveSlot cancelSlot) && IsSkillReady(cancelSlot))
                {
                    TryStartMove(cancelSlot);
                    return;
                }
            }

            // Kết thúc Recovery
            if (_stateFrame >= _activeMove.TotalFrames)
            {
                _activeMove = null;
                ChangeState(FighterState.Idle);
            }
        }

        private void CheckMeleeHitbox(MoveDataSO move)
        {
            Vector3 center = GetWorldHitboxCenter(move);
            Collider[] hits = Physics.OverlapBox(
                center,
                move.hitboxSize * 0.5f,
                Quaternion.identity,
                hurtboxLayer,
                QueryTriggerInteraction.Collide);

            foreach (Collider col in hits)
            {
                if (!col.TryGetComponent(out Hurtbox hurtbox)) continue;
                if (hurtbox.Owner == null || hurtbox.Owner == this) continue;

                _moveHasHit = true;
                hurtbox.Owner.ReceiveHit(this, move, center);
                return;
            }
        }

        private void SpawnProjectile(MoveDataSO move)
        {
            Vector3 offset = move.projectileSpawnOffset;
            offset.x *= FacingDirection;
            Vector3 spawnPos = transform.position + offset;
            spawnPos.z = 0f;

            GameObject go = Instantiate(move.projectilePrefab, spawnPos, Quaternion.identity);
            if (go.TryGetComponent(out Projectile proj))
            {
                proj.Initialize(this, move, FacingDirection);
            }
        }

        /// <summary>
        /// Xử lý khi đấu sĩ này bị đối thủ đánh trúng (cận chiến hoặc đạn).
        /// </summary>
        public void ReceiveHit(FighterController attacker, MoveDataSO move, Vector3 hitPoint)
        {
            if (CurrentState == FighterState.KO || _invulnFramesRemaining > 0) return;

            int pushDir = transform.position.x >= attacker.transform.position.x ? 1 : -1;
            bool isBlocking = (CurrentState == FighterState.Block || CurrentState == FighterState.Blockstun)
                              && IsGrounded
                              && !move.breaksGuard;

            if (isBlocking)
            {
                CurrentHealth = Mathf.Max(1, CurrentHealth - move.chipDamage); // Chip damage không tự giết nếu đang đỡ
                OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

                _velocity.x = pushDir * move.knockbackOnBlock.x;
                _stunFramesRemaining = move.blockstunFrames;
                ChangeState(FighterState.Blockstun);

                SpawnVfx(move.blockVfxPrefab, hitPoint);
                PlaySfx(move.blockSfx);
                HitstopManager.Instance?.TriggerHitstop(Mathf.Max(2, move.hitstopFrames - 2));
                return;
            }

            // Đánh trúng (hoặc bị phá đỡ bởi Chiêu 2 Guard Break)
            int minHp = _isTrainingMode ? 1 : 0;
            CurrentHealth = Mathf.Max(minHp, CurrentHealth - move.damage);
            _trainingHealTimer = 0f;
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

            _comboReceivedCount++;
            OnComboHitTaken?.Invoke(_comboReceivedCount);

            _velocity = new Vector2(pushDir * move.knockbackOnHit.x, move.knockbackOnHit.y);
            _activeMove = null;
            _shakeDuringHitstop = true;

            SpawnVfx(move.hitVfxPrefab, hitPoint);
            PlaySfx(move.hitSfx);
            HitstopManager.Instance?.TriggerHitstop(move.hitstopFrames);

            if (CurrentHealth <= 0)
            {
                ChangeState(FighterState.KO);
                OnKO?.Invoke(this);
            }
            else if (move.causesKnockdown)
            {
                ChangeState(FighterState.Knockdown);
            }
            else
            {
                _stunFramesRemaining = move.hitstunFrames;
                ChangeState(FighterState.Hitstun);
            }
        }

        private void ApplyPhysicsAndBounds(float dt)
        {
            float grav = characterData != null ? characterData.gravity : -34f;
            float fallMult = characterData != null ? characterData.fallGravityMultiplier : 1.45f;

            if (!IsGrounded || _velocity.y > 0f)
            {
                float effectiveGrav = _velocity.y < 0f ? grav * fallMult : grav;
                _velocity.y += effectiveGrav * dt;
            }

            Vector3 pos = transform.position;
            pos.x += _velocity.x * dt;
            pos.y += _velocity.y * dt;
            pos.z = 0f; // Khóa tuyệt đối trên mặt phẳng 2.5D

            if (pos.y <= groundY)
            {
                pos.y = groundY;
                if (_velocity.y < 0f) _velocity.y = 0f;
            }

            pos.x = Mathf.Clamp(pos.x, _stageMinX, _stageMaxX);
            transform.position = pos;
        }

        /// <summary>
        /// Đẩy mềm 2 nhân vật nếu đứng quá sát nhau (Pushbox) để không bị chồng hình.
        /// </summary>
        private void ResolvePushboxWithOpponent()
        {
            if (_opponent == null || CurrentState == FighterState.KO || _opponent.CurrentState == FighterState.KO) return;

            float verticalDiff = Mathf.Abs(transform.position.y - _opponent.transform.position.y);
            if (verticalDiff > 1.5f) return; // Cho phép nhảy qua đầu nhau (Cross-up)

            float dx = transform.position.x - _opponent.transform.position.x;
            float minDist = pushboxRadius * 2f;
            float absDx = Mathf.Abs(dx);

            if (absDx < minDist)
            {
                float pushSign = absDx < 0.001f ? -FacingDirection : Mathf.Sign(dx);
                float overlap = (minDist - absDx) * 0.5f;
                Vector3 pos = transform.position;
                pos.x = Mathf.Clamp(pos.x + pushSign * overlap, _stageMinX, _stageMaxX);
                transform.position = pos;
            }
        }

        private bool IsTryingToBlock()
        {
            if (!IsGrounded) return false;
            return _input.IsHoldingBlock;
        }

        private void UpdateFacingTowardOpponent()
        {
            if (_opponent == null || !IsGrounded) return;
            float dx = _opponent.transform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f)
            {
                int desiredDir = dx >= 0f ? 1 : -1;
                if (desiredDir != FacingDirection)
                {
                    FacingDirection = desiredDir;
                    ApplyVisualFacing();
                }
            }
        }

        private void ApplyVisualFacing()
        {
            if (visualRoot != null)
            {
                visualRoot.rotation = Quaternion.Euler(0f, FacingDirection > 0 ? 90f : -90f, 0f);
            }
        }

        private void ChangeState(FighterState newState)
        {
            CurrentState = newState;
            _stateFrame = 0;

            switch (newState)
            {
                case FighterState.Idle: PlayAnimatorState("Idle"); break;
                case FighterState.Move: PlayAnimatorState("Move"); break;
                case FighterState.Jump: PlayAnimatorState("Jump"); break;
                case FighterState.Block: PlayAnimatorState("Block"); break;
                case FighterState.Hitstun: PlayAnimatorState("Hit"); break;
                case FighterState.Blockstun: PlayAnimatorState("Block"); break;
                case FighterState.Knockdown: PlayAnimatorState("Knockdown"); break;
                case FighterState.KO: PlayAnimatorState("KO"); break;
            }
        }

        private void PlayAnimatorState(string stateName)
        {
            if (animator == null || string.IsNullOrEmpty(stateName)) return;
            if (animator.HasState(0, Animator.StringToHash(stateName)))
            {
                animator.CrossFade(stateName, 0.05f, 0, 0f);
            }
        }

        private void SetAnimatorFloat(string paramName, float value)
        {
            if (animator == null) return;
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == paramName && p.type == AnimatorControllerParameterType.Float)
                {
                    animator.SetFloat(paramName, value);
                    return;
                }
            }
        }

        private void SpawnVfx(GameObject prefab, Vector3 pos)
        {
            if (prefab == null) return;
            GameObject vfx = Instantiate(prefab, pos, Quaternion.identity);
            Destroy(vfx, 2f);
        }

        private void PlaySfx(AudioClip clip)
        {
            if (audioSource == null || clip == null) return;
            audioSource.PlayOneShot(clip);
        }

        private Vector3 GetWorldHitboxCenter(MoveDataSO move)
        {
            Vector3 offset = move.hitboxOffset;
            offset.x *= FacingDirection;
            return transform.position + offset;
        }

        private void OnDrawGizmos()
        {
            // Vẽ Pushbox màu vàng
            Gizmos.color = new Color(1f, 0.9f, 0.1f, 0.4f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.9f, new Vector3(pushboxRadius * 2f, 1.8f, 0.8f));

            // Vẽ Hitbox màu đỏ đúng lúc chiêu đang Active trong Scene View để dễ cân chỉnh
            if (Application.isPlaying && CurrentState == FighterState.Attack && _activeMove != null)
            {
                bool isActive = _stateFrame >= _activeMove.startupFrames &&
                                _stateFrame < (_activeMove.startupFrames + _activeMove.activeFrames);
                if (isActive && _activeMove.projectilePrefab == null)
                {
                    Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.75f);
                    Gizmos.DrawCube(GetWorldHitboxCenter(_activeMove), _activeMove.hitboxSize);
                }
            }
        }
    }
}
