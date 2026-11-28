using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum ComboState
{
    None,
    Attack1,
    Attack2,
    Attack3,
    Attack4,
    Attack5,
   
    Charge1, 
    Charge2, 
    Charge3, 
    Charge4, 
    Charge5  
}
public class PlayerCombo : MonoBehaviour
{
    [Header("⚔️ Character Combat Stats")]
    public float currentAttackPower = 100f;

    public bool debugOverrideAttackPower = false;

    PlayerState playerState;
    PlayerController playerController;
    private CharecterAnimations attackAnim;
    private Rigidbody2D rb;
    public Animator myNativeAnimator;

    private bool ActivateResetTimer;
    private float defultComboTimer = .6f;
    private float currentComboTimer;
    public ComboState currentComboState;

    public bool isAttacking;

    private ComboState activeStrikeSnapshot = ComboState.None;


    [Header("Attack Movement")]
    public float basicStepForce = 3f;
    public float finisherStepForce = 7f;

    [Header("Combat Tuning")]
    public float attackRange = 1.5f;
    public float finisherRangeMultiplier = 1.66f;
    public float basicHitLagDuration = 0.08f;
    public float finisherHitLagDuration = 0.15f;

    [Header("Combat Tuning (Loaded Dynamically)")]
    [Tooltip("This value is automatically overwritten at runtime by your chosen CharacterData profile!")]
    public float baseAttackRadius = 1.5f; // Acts as a fallback baseline


    [Header("Anti-Frame Skip Tuning")]
    private bool inputQueuedForNextAttack = false;

    [Tooltip("The absolute minimum time an animation MUST play before the next combo step is allowed to execute. Adjust this to match your sprite speeds!")]
    public float minimumTimeBetweenStrikes = 0.28f;
    private float lastStrikeTime;

    // Defines the precise frame window near the end of an animation where 
    // tapping the key saves your next attack (e.g., between 20% and 90% of the clip)
    public float comboBufferWindow = 0.45f;

    [Header("Rhythmic Pacing Tuning")]
    [Tooltip("How long each basic attack animation clip literally takes to play (in seconds).")]
    public float attackClipDuration = 0.35f;

    [Tooltip("The extra pause window the game MUST wait AFTER the animation finishes before allowing the next combo step to fire.")]
    public float postAttackPauseWindow = 0.15f;

    private float nextAllowedStrikeTime;

    [Header("🔥 Musou Special Gauge Matrix")]
    [SerializeField] private UnityEngine.UI.Slider musouBarSlider;

    public float maxMusouEnergy { get; set; }
    public float _currentMusouEnergy;

    [Tooltip("How long your special invincibility and damage-boost attack flurry lasts (in seconds).")]
    public float musouSpecialDuration = 2.5f;
    public bool isExecutingMusouSpecial = false;

  
    // 🟢 FIXED: Expose the Fill Image directly to the inspector!
    [Tooltip("Drag and drop your slider's child 'Fill' Image component straight into this slot.")]
    [SerializeField] private UnityEngine.UI.Image musouFillImage;

    private bool alternateStrike = false;

    private Color originalBarColor;

    public CharacterData selectedCharacterProfile;

    [Header("🔥 Musou Flash Customization")]
    [Tooltip("The color the bar will vividly pop to the exact frame it hits maximum capacity.")]
    public Color maxFlashTargetColor = Color.white;

    [Tooltip("How long the complete flash cycle takes from start to finish (in seconds).")]
    public float maxFlashTotalDuration = 0.24f;

    private bool hasFlashedMax = false;
    private bool isCurrentlyFlashingBar = false; // Blocks UpdateMusouUI from fighting the flash

    // This securely buffers our custom flash intensity calculation apart from standard slider math
    private float customFlashIntensity = 0f;

    [Header("🔥 Musou Crisis Passive Fill Tuning")]
    [Tooltip("Amount of energy gained when taking a physical hit from an enemy unit.")]
    public float musouGainPerHitTaken = 5f;

    [Tooltip("The health percentage threshold (0.0 to 1.0) where passive regeneration activates (e.g., 0.30 = 30% health).")]
    [Range(0f, 1f)]
    public float passiveRegenHealthThreshold = 0.30f;

    [Tooltip("How much energy fills per second when sitting below the health threshold margin.")]
    public float passiveRegenEnergyPerSecond = 5f;

    // Cache reference to optimize health parameter checking frame-by-frame
    private PlayerHealth cachedPlayerHealth;

    public float musouPixelsPerPoint = 1.2f; // Match or adjust relative to your health bar scaling!

    private RectTransform musouSliderRect;

    [Header("🔥 Musou Time Scaling")]
    [Tooltip("How many additional seconds are added to the ultimate special duration for EVERY SINGLE individual unit of Max Musou Capacity gained over 100 (e.g., 0.05 means +0.5 seconds per +10 item upgrade).")]
    public float bonusSecondsPerMusouUp = 0.05f;

    // The absolute hard ceiling limit your capacity can ever reach
    [Tooltip("The absolute maximum limit your Max Musou Capacity can reach via permanent upgrades.")]
    public float universalMaxMusouCap = 200f;

    [Header("Combo Audio Pools")]
    [Tooltip("Drag and drop your raw audio clip files directly from your project folders into this list layout slot!")]
    public List<AudioClip> attackSoundClips = new List<AudioClip>(); // 🟩 FIXED: Changed from string to AudioClip assets!

    public AudioClip defaultHitImpactClip;

    private bool canAdvanceCombo = false; // ◄── THE INTERLOCK LOCK: Set to false by default!

    private bool hasStruckTargetsThisSwing = false;

    private float safetyUnlockTime = 0f;

    [Header("🔥 Custom Attack Lunge Matrix")]
    public float lightLungeSpeed = 8f;
    public float heavyLungeSpeed = 15f;
    [Range(0.01f, 0.5f)] public float lungeActiveDuration = 0.12f;
    private Coroutine activeLungeRoutine;

    [Header("🎯 Selective AOE Configuration")]
    [Tooltip("If checked, Charge 1 will act as a full circular crowd-clearing sweep.")]
    public bool charge1IsAOE = false;

    [Tooltip("If checked, Charge 2 will act as a full circular crowd-clearing sweep.")]
    public bool charge2IsAOE = false;

    [Tooltip("If checked, Charge 3 will act as a full circular crowd-clearing sweep.")]
    public bool charge3IsAOE = false;

    [Tooltip("If checked, Charge 4 will act as a full circular crowd-clearing sweep.")]
    public bool charge4IsAOE = true; // Enabled by default for your main finisher!

 

    [Tooltip("If checked, your Musou ultimate flurry attacks will explode into full circular crowd-clearing sweeps around the player.")]
    public bool musouIsAOE = false;

    [Tooltip("The explicit circle radius size used during ultimate flurry strikes if 'musouIsAOE' is checked.")]
    public float musouAOERadius = 6.0f;

    [Header("💥 AOE Blast Zone Tuning")]
    [Tooltip("Base damage dealt by standard light attacks.")]
    public float lightAttackDamage = 10f;

    [Tooltip("Base knockback multiplier applied to standard light attacks.")]
    public float lightAttackKnockback = 0.5f;

    [Tooltip("Damage multiplier applied to heavy finisher/charge attacks (e.g., 2.5 means 250% damage).")]
    public float heavyFinisherDamageMultiplier = 2.5f;

    [Tooltip("Knockback multiplier applied to heavy finisher/charge attacks.")]
    public float heavyFinisherKnockback = 2.5f;

    [Header("📐 Selective AOE Hitbox Radii Customization")]
    [Tooltip("The explicit circle radius size used if Charge 1 is checked as an AOE strike.")]
    public float charge1AOERadius = 2.5f;

    [Tooltip("The explicit circle radius size used if Charge 2 is checked as an AOE strike.")]
    public float charge2AOERadius = 3.0f;

    [Tooltip("The explicit circle radius size used if Charge 3 is checked as an AOE strike.")]
    public float charge3AOERadius = 3.5f;

    [Tooltip("The explicit circle radius size used if Charge 4 is checked as an AOE strike.")]
    public float charge4AOERadius = 5.0f;

    

    [Header("🏹 Charge Attack Projectile Options")]
    [Tooltip("Check the boxes for whichever Charge attacks should fire projectiles instead of melee sweeps.")]
    public bool charge1IsProjectile = false;
    public bool charge2IsProjectile = false;
    public bool charge3IsProjectile = false;
    public bool charge4IsProjectile = false;
    

    [Tooltip("Optional separate projectile prefab for Charge attacks. If left empty, it uses your Musou projectile prefab.")]
    public GameObject chargeProjectilePrefab;

    [Range(1, 15)] public int chargeProjectileCount = 3;
    public float chargeSpreadArcAngle = 25f;
    public float chargeSpawnSeparation = 0.25f;
    public float chargeProjectileSpeed = 12.0f;


    [Header("🔥 Musou Time Scaling")]
    [Tooltip("If checked, the Musou special ignores hardcoded timers and runs strictly for the exact length of your clip!")]
    public bool useNativeAnimationTiming = true;

    [Header("🏹 Musou Projectile Configuration")]
    [Tooltip("If checked, your Musou ultimate attacks will fire projectiles forward instead of calculating close-range circular sweeps.")]
    public bool musouIsProjectile = false;

    [Tooltip("The projectile prefab (like an arrow, blade wave, or energy ball) to instantiate during the ultimate flurry.")]
    public GameObject musouProjectilePrefab;

    [Tooltip("The speed at which the fired Musou projectiles travel forward.")]
    public float musouProjectileSpeed = 12.0f;

    [Header("🏹 Musou Projectile Configuration")]
    [Tooltip("🟢 CHECK THIS FOR QUICK TESTING! Forces the script to bypass Character Select on Start so you can test your projectile prefabs instantly.")]
    public bool debugForceTestingProjectile = false;

    private float lastExecutedHitScanTime = 0f;

    [Header("🏹 Musou Projectile Configuration")]
    [Tooltip("How many projectiles to spawn simultaneously in an arc on every single fire cycle.")]
    [Range(1, 15)] public int musouProjectileCount = 3;

    [Tooltip("The total width of the fan-fire spread arc in degrees. A value of 30f splits the angles evenly from side to side.")]
    public float musouSpreadArcAngle = 30f;

    [Tooltip("The starting physical gap spacing between each spawned projectile when they are instantiated.")]
    public float musouSpawnPositionSeparation = 0.25f;

    void Awake()
    {
        attackAnim = GetComponent<CharecterAnimations>();
        playerController = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();

        myNativeAnimator = GetComponent<Animator>();
        if (myNativeAnimator == null)
        {
            myNativeAnimator = GetComponentInChildren<Animator>();
        }
    }

    private void Start()
    {
        currentComboTimer = defultComboTimer;
        currentComboState = ComboState.None;

        nextAllowedStrikeTime = Time.time;
        inputQueuedForNextAttack = false;

        if (selectedCharacterProfile != null)
        {
            maxMusouEnergy = Mathf.Max(selectedCharacterProfile.maxMusouCapacity, 100f);

            // Only overwrite currentAttackPower if you aren't manually testing it in the Inspector!
            if (!debugOverrideAttackPower)
            {
                currentAttackPower = Mathf.Max(selectedCharacterProfile.attackPower, 10f);
            }

            // 2. Inside PlayerCombo.Start(), right where you load maxMusouEnergy from selectedCharacterProfile:
            if (selectedCharacterProfile != null)
            {
                maxMusouEnergy = Mathf.Max(selectedCharacterProfile.maxMusouCapacity, 100f);
                currentAttackPower = Mathf.Max(selectedCharacterProfile.attackPower, 10f);
                selectedCharacterProfile = CharacterSelectManager.Instance.GetSelectedCharacter();
            }

            // 1. Always load normal character stats & Charge AOE radii first so they never break during testing
            if (selectedCharacterProfile != null)
            {
                maxMusouEnergy = Mathf.Max(selectedCharacterProfile.maxMusouCapacity, 100f);

                float calculatedReach = Mathf.Max(selectedCharacterProfile.uniqueAttackRadius, 1.6f);
                InitializeCharacterRange(calculatedReach);
                attackRange = calculatedReach;

                // Load Musou projectile settings from CharacterData
                musouIsProjectile = selectedCharacterProfile.isMusouRangedUnit;
                musouProjectilePrefab = selectedCharacterProfile.musouProjectileAssetPrefab;
                musouProjectileCount = Mathf.Max(1, selectedCharacterProfile.musouProjectileCount);
                musouSpreadArcAngle = selectedCharacterProfile.musouSpreadArcAngle;
                musouSpawnPositionSeparation = selectedCharacterProfile.musouSpawnSeparation;
                musouProjectileSpeed = selectedCharacterProfile.projectileMovementSpeedScalar > 1f ?
                    selectedCharacterProfile.projectileMovementSpeedScalar : 12.0f;

                // Load Charge 1-5 projectile settings from CharacterData
                charge1IsProjectile = selectedCharacterProfile.charge1IsProjectile;
                charge2IsProjectile = selectedCharacterProfile.charge2IsProjectile;
                charge3IsProjectile = selectedCharacterProfile.charge3IsProjectile;
                charge4IsProjectile = selectedCharacterProfile.charge4IsProjectile;
                chargeProjectilePrefab = selectedCharacterProfile.chargeProjectileAssetPrefab;
                chargeProjectileCount = Mathf.Max(1, selectedCharacterProfile.chargeProjectileCount);
                chargeSpreadArcAngle = selectedCharacterProfile.chargeSpreadArcAngle;
                chargeSpawnSeparation = selectedCharacterProfile.chargeSpawnSeparation;
                chargeProjectileSpeed = selectedCharacterProfile.chargeProjectileSpeed > 1f ?
                    selectedCharacterProfile.chargeProjectileSpeed : 12.0f;

                if (myNativeAnimator != null && selectedCharacterProfile.animatorController != null)
                {
                    myNativeAnimator.runtimeAnimatorController = selectedCharacterProfile.animatorController;
                    myNativeAnimator.Rebind();
                    myNativeAnimator.Update(0f);
                }

                if (playerController == null) playerController = GetComponent<PlayerController>();
                if (playerController != null)
                {
                    playerController.moveSpeed = selectedCharacterProfile.moveSpeed;
                }
            }
            else
            {
                maxMusouEnergy = 100f;
                attackRange = baseAttackRadius;
            }

            // 2. Apply testing override AFTER normal stats load so Charge AOEs and Animator bindings stay intact!
            if (debugForceTestingProjectile)
            {
                musouIsProjectile = true;
                Debug.Log("<color=lime>[PROJECTILE TESTING ACTIVATED]:</color> Using local Inspector projectile settings while preserving normal stats.");
            }

            // Initialize the canvas UI graphic containers cleanly
            InitMusouGauge();

            if (CharacterSelectManager.Instance != null)
            {
                CharacterSelectManager.Instance.BindActivePlayerToUI(this);
            }
        }
    }

    private float hitstopFreezeStartTime = -1f;

    void Update()
    {
        TrackMusouSpecialInput();
        ProcessLowHealthPassiveGain();

        if (isExecutingMusouSpecial) return;

        // 1. HITSTOP SPEED FAILSAFE: Prevent HitLagManager from leaving myNativeAnimator.speed stuck at 0f!
        if (myNativeAnimator != null && myNativeAnimator.speed == 0f)
        {
            if (hitstopFreezeStartTime < 0f) hitstopFreezeStartTime = Time.time;

            // If hitstop lasts longer than 0.25s, force restore animator speed so combo resets can run!
            if (Time.time - hitstopFreezeStartTime > 0.25f)
            {
                myNativeAnimator.speed = 1f;
                hitstopFreezeStartTime = -1f;
            }
            else
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                return;
            }
        }
        else
        {
            hitstopFreezeStartTime = -1f;
        }

        ComboAttacks();
        ResetComboState();

        // 2. MOVEMENT UNLOCK FAILSAFE: Guarantee isAttacking clears when the combo timer finishes
        if (isAttacking && currentComboTimer <= 0f)
        {
            FinishAttack();
        }
    }


    public void InitializeCharacterRange(float customRangeData)
    {
        baseAttackRadius = customRangeData;
       
    }
    public void ProcessHeroAttackInput(InputAction.CallbackContext context)
    {
        // 🟢 FILTER 1: Only allow execution on the exact frame the key is pressed down!
        if (!context.performed) return;

        if (currentComboState == ComboState.Attack5) return;

        // 🟢 FILTER 2: Safe clock pacing checks
        if (Time.time < nextAllowedStrikeTime)
        {
            inputQueuedForNextAttack = true;
           
            return;
        }

        inputQueuedForNextAttack = false;
        ExecuteNextComboStrike();
    }

    public void ComboAttacks()
    {
        if (isExecutingMusouSpecial) return;

        // 1. LIGHT ATTACK INPUT (J Key / Fire1)
        if (Input.GetButtonDown("Fire1"))
        {
            if (currentComboState == ComboState.Attack5) return;

            if (isAttacking)
            {
                // Mash protection: Queue up your intent safely without skipping states!
                inputQueuedForNextAttack = true;
                return;
            }

            // Starting fresh from neutral idle stance
            inputQueuedForNextAttack = false;
            ExecuteNextComboStrike(false);
        }

        // 2. HEAVY CHARGE ATTACK INPUT (I Key / Fire2)
        if (Input.GetButtonDown("Fire2"))
        {
            if (isAttacking && inputQueuedForNextAttack) return;

            if (isAttacking)
            {
                switch (currentComboState)
                {
                    case ComboState.Attack1: currentComboState = ComboState.Charge1; break;
                    case ComboState.Attack2: currentComboState = ComboState.Charge2; break;
                    case ComboState.Attack3: currentComboState = ComboState.Charge3; break;
                    case ComboState.Attack4: currentComboState = ComboState.Charge4; break;
                    default: return;
                }

                inputQueuedForNextAttack = false;
                ExecuteNextComboStrike(true);
            }
            else
            {
                currentComboState = ComboState.Charge1;
                inputQueuedForNextAttack = false;
                ExecuteNextComboStrike(true);
            }
        }
    }


    private float comboFinisherSafetyGraceWindow = 0f;

    private void ExecuteNextComboStrike(bool triggerChargeAttack)
    {
        canAdvanceCombo = false;
        inputQueuedForNextAttack = false;

        // Fetch and reset CharacterAnimations abstraction layer cleanly
        CharecterAnimations animScript = GetComponent<CharecterAnimations>();
        if (animScript == null) animScript = GetComponentInChildren<CharecterAnimations>();
        if (animScript != null)
        {
            animScript.ResetAllAttackStates();
        }

        if (!triggerChargeAttack)
        {
            if (currentComboState == ComboState.None)
            {
                currentComboState = ComboState.Attack1;
            }
        }

        ComboState absoluteStrikeSnapshot = currentComboState;
        string requiredParameterName = absoluteStrikeSnapshot.ToString().ToLower();

        ResetHitboxGateForNextSwing();

        // Check animator integrity
        if (myNativeAnimator == null)
        {
            myNativeAnimator = GetComponent<Animator>();
            if (myNativeAnimator == null) myNativeAnimator = GetComponentInChildren<Animator>();
        }

        if (myNativeAnimator != null && !HasAnimatorParameter(myNativeAnimator, requiredParameterName))
        {
            if (!triggerChargeAttack && currentComboState != ComboState.None)
            {
                currentComboState = ComboState.None;
                ExecuteNextComboStrike(false);
            }
            else
            {
                FinishAttack();
            }
            return;
        }

        currentComboState = absoluteStrikeSnapshot;

        bool isHeavyStrike = currentComboState >= ComboState.Charge1 || currentComboState == ComboState.Attack5;
        float currentStrikeMaxDuration = isHeavyStrike ? 0.85f : attackClipDuration;
        float totalLockDuration = currentStrikeMaxDuration + postAttackPauseWindow;

        nextAllowedStrikeTime = Time.time + totalLockDuration;
        safetyUnlockTime = Time.time + currentStrikeMaxDuration;
        lastStrikeTime = Time.time;

        if (triggerChargeAttack)
        {
            // 🟢 EXTEND THE SAFETY WINDOW FOR HEAVY CHARGES
            comboFinisherSafetyGraceWindow = Time.time + 0.25f;
        }
        else
        {
            comboFinisherSafetyGraceWindow = 0f;
        }
        ActivateResetTimer = true;
        currentComboTimer = defultComboTimer;
        isAttacking = true;

        if (playerController != null)
        {
            playerController.currentState = PlayerState.attack;
        }

        if (activeLungeRoutine != null) StopCoroutine(activeLungeRoutine);
        activeLungeRoutine = StartCoroutine(SmoothLungeMovementCo(isHeavyStrike));

        if (myNativeAnimator != null)
        {
            // Master flush: wipe out competing bool variables cleanly 
            string[] allComboParams = new string[]
            {
            "attack1", "attack2", "attack3", "attack4", "attack5",
            "charge1", "charge2", "charge3", "charge4", "charge5"
            };

            foreach (string paramName in allComboParams)
            {
                if (paramName != requiredParameterName) // Protect current selection
                {
                    myNativeAnimator.SetBool(paramName, false);
                }
            }

            // Securely activate target charge condition line step
            myNativeAnimator.SetBool(requiredParameterName, true);
        }

        // Call your delayed hit scanner pass
        StartCoroutine(DelayedHitScanRoutine(absoluteStrikeSnapshot, isHeavyStrike));
    }
    private void ExecuteNextComboStrike()
    {
        inputQueuedForNextAttack = false;

        CharecterAnimations animScript = GetComponent<CharecterAnimations>();
        if (animScript == null) animScript = GetComponentInChildren<CharecterAnimations>();
        if (animScript != null)
        {
            animScript.ResetAllAttackStates();
        }

        currentComboState++; // Moves from Attack1 -> Attack2 -> Attack3 fluidly

        float totalLockDuration = attackClipDuration + postAttackPauseWindow;
        nextAllowedStrikeTime = Time.time + totalLockDuration;

        ActivateResetTimer = true;
        currentComboTimer = defultComboTimer;
        isAttacking = true;

        if (playerController != null)
        {
            playerController.currentState = PlayerState.attack;
        }

        switch (currentComboState)
        {
            case ComboState.Attack1: attackAnim.Attack1(); break;
            case ComboState.Attack2: attackAnim.Attack2(); break;
            case ComboState.Attack3: attackAnim.Attack3(); break;
            case ComboState.Attack4: attackAnim.Attack4(); break;
            case ComboState.Attack5: attackAnim.Attack5(); break;
        }
    }
    public void ResetComboState()
    {
        if (!isAttacking) return; // 🟢 CRITICAL FIX: Stop FinishAttack() from running every frame when not attacking!

        currentComboTimer -= Time.deltaTime;

        if (currentComboState >= ComboState.Charge1)
        {
            if (Time.time >= comboFinisherSafetyGraceWindow && Time.time >= safetyUnlockTime)
            {
                FinishAttack();
            }
            return;
        }
        else
        {
            if (inputQueuedForNextAttack && Time.time >= nextAllowedStrikeTime)
            {
                inputQueuedForNextAttack = false;

                if (currentComboState >= ComboState.Attack1 && currentComboState < ComboState.Attack5)
                {
                    currentComboState++;
                }

                ExecuteNextComboStrike(false);
                return;
            }
        }

        if (currentComboTimer <= 0)
        {
            FinishAttack();
        }
    }


    private bool HasAnimatorParameter(Animator animatorComponent, string paramName)
    {
        foreach (AnimatorControllerParameter param in animatorComponent.parameters)
        {
            // Verifies spelling completely independent of case-sensitivity
            if (param.name.ToLower() == paramName.ToLower()) return true;
        }
        return false;
    }

    public void ResetHitboxGateForNextSwing()
    {
        hasStruckTargetsThisSwing = false;
    }

    public void FinishAttack()
    {
        // At the top of PlayerCombo.FinishAttack():
        Debug.Log("<color=lime>[FINISH ATTACK]:</color> Attack ended, unlocking movement!");


        //isAnimationLocked = false;
        isAttacking = false;
        inputQueuedForNextAttack = false;
        currentComboState = ComboState.None;
        ActivateResetTimer = false;
        ResetHitboxGateForNextSwing();

        if (playerController != null)
        {
            playerController.currentState = PlayerState.idle; // Restores free-movement control cleanly!
        }

        // Master Flush: Set every single attack and charge bool back to false on combo expiration
        if (myNativeAnimator != null)
        {
            string[] allComboParams = {
                "attack1", "attack2", "attack3", "attack4", "attack5",
                "charge1", "charge2", "charge3", "charge4", "charge5"
            };

            for (int i = 0; i < allComboParams.Length; i++)
            {
                myNativeAnimator.SetBool(allComboParams[i], false);
            }
        }

    
    }

    public void UnlockComboWindow()
    {
        canAdvanceCombo = true;
    }

    /// <summary>
    /// Place this keyframe event at the absolute final frame of your attack animations.
    /// It ensures that if the player did NOT click any buttons, the state resets safely back to None.
    /// </summary>
    public void ClearComboLockOnAnimationEnd()
    {
        canAdvanceCombo = false;
        if (!inputQueuedForNextAttack)
        {
            currentComboState = ComboState.None;
            isAttacking = false;
            if (playerController != null) playerController.currentState = PlayerState.idle;
        }
    }


    private void InitMusouGauge()
    {
        if (selectedCharacterProfile == null && CharacterSelectManager.Instance != null)
        {
            selectedCharacterProfile = CharacterSelectManager.Instance.GetSelectedCharacter();
        }

        if (musouBarSlider == null)
        {
            GameObject musouGo = GameObject.Find("Musou Slider");
            if (musouGo != null) musouBarSlider = musouGo.GetComponent<UnityEngine.UI.Slider>();

            if (musouBarSlider == null)
            {
                GameObject taggedGo = GameObject.FindWithTag("MusouBar");
                if (taggedGo != null) musouBarSlider = taggedGo.GetComponent<UnityEngine.UI.Slider>();
            }
        }

        if (musouFillImage == null && musouBarSlider != null)
        {
            Transform explicitFillTransform = musouBarSlider.transform.Find("Fill Area/Fill");
            if (explicitFillTransform != null) musouFillImage = explicitFillTransform.GetComponent<UnityEngine.UI.Image>();
        }

        if (selectedCharacterProfile != null)
        {
            maxMusouEnergy = Mathf.Max(selectedCharacterProfile.maxMusouCapacity, 100f);
        }
        else
        {
            maxMusouEnergy = 100f;
        }

        _currentMusouEnergy = 0f;

        if (musouFillImage != null)
        {
            // Lock down a pristine full-opacity baseline color channel 
            Color solidAlphaColor = musouFillImage.color;
            solidAlphaColor.a = 1f;
            originalBarColor = solidAlphaColor;
        }

        // 🔥 THE RACE CONDITION BYPASS:
        // Instead of forcing value metrics onto the canvas this exact frame, 
        // start a short routine that waits for Unity's rendering loops to settle!
        StartCoroutine(DelayedUIRefreshRoutineCo());
    }

    // 🔥 THE INITIALIZATION REFRESH TIMELINE:
    private System.Collections.IEnumerator DelayedUIRefreshRoutineCo()
    {
        // Wait until all layout loops, Canvas builders, and parents are fully drawn
        yield return new WaitForEndOfFrame();

        if (maxMusouEnergy <= 0) maxMusouEnergy = 100f;

        // Forcefully push metrics once layout calculations are established [1]
        UpdateMusouUI();

      
    }
    public void TrackMusouSpecialInput()
  {
      // 🔥 Only pulse back and forth if it's already full AND the entry flash routine is done
      if (musouFillImage != null && currentMusouEnergy >= maxMusouEnergy && !isExecutingMusouSpecial && hasFlashedMax)
      {
          // Your existing pulse line
          float pulseWave = 0.3f + Mathf.PingPong(Time.unscaledTime * 4.5f, 0.7f);
          musouFillImage.color = Color.Lerp(Color.yellow, Color.white, pulseWave);
      }

      // Input listeners
      if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetButtonDown("Submit"))
      {
          if (currentMusouEnergy >= maxMusouEnergy && !isExecutingMusouSpecial)
          {
              StartCoroutine(ExecuteMusouSpecialAttackCo());
          }
      }
  }

    private void TriggerMusouFlurryStrike()
    {
        // 🟢 FIXED: CheckForHit() has been completely removed from here!
        // Your timeline Animation Event keyframe will handle firing it perfectly.

        CharecterAnimations animScript = GetComponent<CharecterAnimations>();
        if (animScript == null) animScript = GetComponentInChildren<CharecterAnimations>();

        if (myNativeAnimator != null)
        {
            if (animScript != null) animScript.ResetAllAttackStates();

            // Inform the animator tree that we are running the ultimate
            if (HasAnimatorParameter(myNativeAnimator, "musou"))
            {
                myNativeAnimator.SetBool("musou", true);
            }

            // Recycle your sprite layers cleanly to restart your animation loop
            // Make sure "Musou" matches your animator state box name EXACTLY!
            myNativeAnimator.Play("Musou", 0, 0f);

            if (animScript != null)
            {
                animScript.Musou();
            }
        }

        // Keep applying forward momentum lunges so your character cuts through dense squads
        float force = basicStepForce * 1.2f;
        Vector2 stepDir = playerController != null ? playerController.lastLookDir : Vector2.down;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(stepDir * force, ForceMode2D.Impulse);
        }
    }
    // Supporting helper routine to house your microsecond frame wind-up window
    private System.Collections.IEnumerator DelayedMusouHitScanRoutineCo(float delayDuration)
    {
        yield return new WaitForSeconds(delayDuration);

        // Only execute the hit pass if the ultimate special wasn't cancelled or interrupted early
        if (isExecutingMusouSpecial)
        {
            CheckForHit();
        }
    }

    private IEnumerator ExecuteMusouSpecialAttackCo()
    {
        isExecutingMusouSpecial = true;
        isAttacking = true;

        float singlePointsEarnedOverBaseline = maxMusouEnergy - 100f;
        if (singlePointsEarnedOverBaseline < 0) singlePointsEarnedOverBaseline = 0f;

        float calculatedDynamicDuration = musouSpecialDuration + (singlePointsEarnedOverBaseline * bonusSecondsPerMusouUp);

        PlayerHealth health = GetComponent<PlayerHealth>() ?? GetComponentInChildren<PlayerHealth>();
        if (health != null) health.invincibilityDuration = calculatedDynamicDuration + 0.5f;

        isCurrentlyFlashingBar = false;
        hasFlashedMax = false;

        if (SoundManager.Instance != null) //SoundManager.Instance.PlaySFX("MusouActivateScream", 1f);
            Time.timeScale = 0.4f;
        yield return new WaitForSecondsRealtime(0.4f);
        Time.timeScale = 1f;

        // Trigger your visual state loops once on start
        TriggerMusouFlurryStrike();

        float elapsedUltimateTime = 0f;
        float projectileFireCooldownTimer = 0f;

        // 📐 TUNING GATEWAY: How fast you shoot projectiles forward when holding the button!
        // Set this to a rapid rate (e.g., 0.15f for an endless stream, or 0.32f to match weapon swings)
        float delayBetweenProjectiles = attackClipDuration > 0.05f ? attackClipDuration : 0.22f;

        while (elapsedUltimateTime < calculatedDynamicDuration && currentMusouEnergy > 0f)
        {
            float delta = Time.deltaTime;
            elapsedUltimateTime += delta;
            projectileFireCooldownTimer -= delta;

            // 🟢 THE CLOCK-DRIVEN FORCE LAUNCHER:
            // If your character is a ranged unit, we bypass animation clip event delays completely 
            // and force the projectile to launch directly from our code loop every fraction of a second!
            if (musouIsProjectile && projectileFireCooldownTimer <= 0f)
            {
                CheckForHit(); // Force fires your projectile spawner code right now!
                projectileFireCooldownTimer = delayBetweenProjectiles;
            }

            // Drain your energy bar smoothly over your dynamic duration bounds
            float burnAmountPerFrame = (maxMusouEnergy / calculatedDynamicDuration) * delta;
            _currentMusouEnergy -= burnAmountPerFrame;
            UpdateMusouUI();

            yield return null;
        }

        // =========================================================================
        // 4. Safe recovery cleanup
        // =========================================================================
        isExecutingMusouSpecial = false;
        isAttacking = false;
        currentComboState = ComboState.None;
        inputQueuedForNextAttack = false;
        _currentMusouEnergy = 0f;

        if (myNativeAnimator != null)
        {
            if (HasAnimatorParameter(myNativeAnimator, "musou"))
            {
                myNativeAnimator.SetBool("musou", false);
            }
            myNativeAnimator.Play("Idle Tree", 0, 0f);
        }

        if (health != null) health.invincibilityDuration = 0.5f;
        if (playerController != null) playerController.currentState = PlayerState.idle;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        UpdateMusouUI();
    }
    private Coroutine flashBarRoutine;

    public float currentMusouEnergy
    {
        get => _currentMusouEnergy;
        set
        {
            if (maxMusouEnergy <= 0) maxMusouEnergy = 10f;

            float safeMax = Mathf.Max(maxMusouEnergy, 10f);
            _currentMusouEnergy = Mathf.Clamp(value, 0f, safeMax);

            if (_currentMusouEnergy >= safeMax)
            {
                if (!hasFlashedMax && !isExecutingMusouSpecial)
                {
                    hasFlashedMax = true;

                    if (isActiveAndEnabled && gameObject.activeInHierarchy)
                    {
                        isCurrentlyFlashingBar = true;
                        if (flashBarRoutine != null) StopCoroutine(flashBarRoutine);
                        flashBarRoutine = StartCoroutine(FlashBarRoutineCo());
                    }
                    else
                    {
                        isCurrentlyFlashingBar = false;
                    }
                }
            }
            else
            {
                hasFlashedMax = false;
                isCurrentlyFlashingBar = false;
            }

            UpdateMusouUI();
        }
    }



    private void UpdateMusouUI()
    {
        if (maxMusouEnergy > universalMaxMusouCap) maxMusouEnergy = universalMaxMusouCap;

        // 🌟 CHANGED: Lowers layout fallback safety down to match your minimum base
        if (maxMusouEnergy <= 0) maxMusouEnergy = 10f;

        if (musouBarSlider != null)
        {
            if (musouSliderRect == null)
            {
                musouSliderRect = musouBarSlider.GetComponent<RectTransform>();
            }

            // 🌟 MATCHES HEALTH BAR DIMENSIONS PERFECTLY:
            if (musouSliderRect != null)
            {
                float calculatedWidth = maxMusouEnergy * musouPixelsPerPoint;
                musouSliderRect.sizeDelta = new Vector2(calculatedWidth, musouSliderRect.sizeDelta.y);
            }

            musouBarSlider.maxValue = maxMusouEnergy;
            musouBarSlider.value = currentMusouEnergy;

            if (musouBarSlider.fillRect != null)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(musouBarSlider.fillRect);
            }
        }

        if (musouFillImage != null && !isCurrentlyFlashingBar)
        {
            musouFillImage.color = (currentMusouEnergy >= maxMusouEnergy) ? Color.yellow : originalBarColor;
        }
    }
      public void GainMusouEnergy(float energyAmount)
    {
        if (isExecutingMusouSpecial) return;

        currentMusouEnergy += energyAmount;

        if (musouBarSlider != null)
        {
            musouBarSlider.value = currentMusouEnergy;
        }
    }

    private IEnumerator FlashBarRoutineCo()
    {
        if (musouFillImage != null)
        {
            for (int i = 0; i < 3; i++)
            {
                musouFillImage.color = Color.white;
                yield return new WaitForSeconds(0.08f);
                musouFillImage.color = Color.yellow;
                yield return new WaitForSeconds(0.08f);
            }
        }

        // Unlock the flag so UpdateMusouUI() keeps the bar solid yellow while full
        isCurrentlyFlashingBar = false;
        UpdateMusouUI();
    }


    public void CheckForHit()
    {
        ComboState effectiveState = (currentComboState != ComboState.None) ? currentComboState : activeStrikeSnapshot;
        float scaledDamage = CalculateAttackDamage(effectiveState);

        // 1. DEBOUNCE GATEWAY: Blocks duplicate hit registration ticks on the same frame
        if (Time.time == lastExecutedHitScanTime) return;
        lastExecutedHitScanTime = Time.time;

        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>() ?? GetComponentInParent<PlayerController>();
        }

        // =========================================================================
        // 🏹 UNIFIED PROJECTILE LAUNCH GATEWAY (MUSOU & CHARGE ATTACKS):
        // =========================================================================
        if (ShouldFireProjectileForCurrentAttack())
        {
            if (isExecutingMusouSpecial)
            {
                FireProjectileVolley(
                    musouProjectilePrefab,
                    musouProjectileCount,
                    musouSpreadArcAngle,
                    musouSpawnPositionSeparation,
                    musouProjectileSpeed,
                    scaledDamage, // Uses scaled Musou damage!
                    1.2f
                );
            }
            else
            {
                GameObject activeChargePrefab = chargeProjectilePrefab != null ? chargeProjectilePrefab : musouProjectilePrefab;
                FireProjectileVolley(
                    activeChargePrefab,
                    chargeProjectileCount,
                    chargeSpreadArcAngle,
                    chargeSpawnSeparation,
                    chargeProjectileSpeed,
                    scaledDamage, // Uses scaled Charge 1-5 damage!
                    1.4f
                );
            }
            return;
        }

        if (isExecutingMusouSpecial && musouIsProjectile)
        {
            Debug.Log($"<color=cyan>[MUSOU WIDE VOLLEY]:</color> Spawning {musouProjectileCount} spaced projectiles!");

            Vector2 baselineLookDir = (playerController != null && playerController.lastLookDir != Vector2.zero)
                ? playerController.lastLookDir.normalized
                : ((transform.localScale.x > 0f) ? Vector2.right : Vector2.left);

            // Core visual anchor centered around the character's chest area
            Vector3 baseFirePos = (Vector3)transform.position + (Vector3.up * 0.5f) + ((Vector3)baselineLookDir * 0.5f);

          
            Vector3 perpendicularSideVector = new Vector3(-baselineLookDir.y, baselineLookDir.x, 0f).normalized;

            float baseCenterAngle = Mathf.Atan2(baselineLookDir.y, baselineLookDir.x) * Mathf.Rad2Deg;
            int totalShots = Mathf.Max(1, musouProjectileCount);

            for (int i = 0; i < totalShots; i++)
            {
                float currentModifierAngle = 0f;
                float currentPositionOffsetFactor = 0f;

                if (totalShots > 1)
                {
                    float fractionFactor = (float)i / (totalShots - 1);

                    // 1. Calculate angular flight trajectories spread
                    currentModifierAngle = (fractionFactor * musouSpreadArcAngle) - (musouSpreadArcAngle * 0.5f);

                    // 2. 🟢 Calculate the physical starting position layout offset across the sideways vector!
                    currentPositionOffsetFactor = (fractionFactor * (totalShots - 1) * musouSpawnPositionSeparation) - (((totalShots - 1) * musouSpawnPositionSeparation) * 0.5f);
                }

                float targetFinalAngle = baseCenterAngle + currentModifierAngle;
                Quaternion targetRotation = Quaternion.Euler(0, 0, targetFinalAngle);

                // Calculate the unique shifted starting spawn location for this specific arrow clone
                Vector3 individualSpawnPoint = baseFirePos + (perpendicularSideVector * currentPositionOffsetFactor);
                individualSpawnPoint.z = -1f; // Safeguard Z depth sorting layer tracks

                float rad = targetFinalAngle * Mathf.Deg2Rad;
                Vector2 individualProjVectorDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;

                GameObject projectileInstance = null;

                if (musouProjectilePrefab != null)
                {
                    try
                    {
                        projectileInstance = Instantiate(musouProjectilePrefab, individualSpawnPoint, targetRotation);
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[PREFAB RECOVERY FAILURE]: {ex.Message}");
                        projectileInstance = null;
                    }
                }

                // Unbreakable Automated Runtime Fallback generation layer
                if (projectileInstance == null)
                {
                    projectileInstance = new GameObject("Musou_Runtime_Arrow_Testing");
                    projectileInstance.transform.position = individualSpawnPoint;
                    projectileInstance.transform.rotation = targetRotation;

                    SpriteRenderer sr = projectileInstance.AddComponent<SpriteRenderer>();
                    sr.color = Color.cyan;
                    sr.sortingLayerName = "Foreground";
                    sr.sortingOrder = 20;

                    sr.sprite = Canvas.GetDefaultCanvasMaterial() != null ? Texture2D.whiteTexture != null ? Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)) : null : null;

                    projectileInstance.AddComponent<BoxCollider2D>().isTrigger = true;
                    projectileInstance.AddComponent<Rigidbody2D>().gravityScale = 0f;

                    MusouProjectile mProj = projectileInstance.AddComponent<MusouProjectile>();
                    mProj.damage = 15f;
                    mProj.knockbackForce = 1.2f;
                    mProj.lifetime = 3.0f;
                }

                Rigidbody2D projRb = projectileInstance.GetComponent<Rigidbody2D>();
                if (projRb != null)
                {
                    projRb.bodyType = RigidbodyType2D.Kinematic;
                    projRb.linearVelocity = individualProjVectorDir * musouProjectileSpeed;
                    projRb.linearVelocity = individualProjVectorDir * musouProjectileSpeed;
                    projRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                }
            }

            if (SoundManager.Instance != null && attackSoundClips != null && attackSoundClips.Count > 0)
            {
                int randomIndex = Random.Range(0, attackSoundClips.Count);
                AudioClip chosenClip = attackSoundClips[randomIndex];
                if (chosenClip != null) SoundManager.Instance.PlaySFX(chosenClip, 0.7f, Random.Range(-0.05f, 0.05f));
            }

            return; // MASTER PROJECTILE BYPASS
        }

        bool isAOEBlast = isExecutingMusouSpecial ? musouIsAOE : IsCurrentAttackConfiguredAsAOE(effectiveState);
        float currentRange = isAOEBlast ? GetCustomAOEHitboxRadius(effectiveState, attackRange) : attackRange;

        // Debug check to verify in the Console that your Charge AOE radius is being used
        if (effectiveState >= ComboState.Charge1)
        {
            Debug.Log($"<color=yellow>[CHARGE HIT CHECK]:</color> State: {effectiveState} | IsAOE: {isAOEBlast} | Radius Used: {currentRange}");
        }

        bool isFinisher = (effectiveState == ComboState.Attack5);
        float damage = scaledDamage;
        float knockbackForce = 0.5f;

        if (isExecutingMusouSpecial)
        {
            knockbackForce = 1.2f;
        }
        else if (isFinisher)
        {
            knockbackForce = 1.5f;
        }


        LayerMask enemyLayer = LayerMask.GetMask("Enemy");

        // Resolve structural direction tracking for close range calculations
        Vector2 attackDir = Vector2.right;
        if (playerController != null && playerController.lastLookDir != Vector2.zero)
        {
            attackDir = playerController.lastLookDir.normalized;
        }
        else
        {
            attackDir = (transform.localScale.x > 0f) ? Vector2.right : Vector2.left;
        }

        Vector2 attackPos = (Vector2)transform.position;
        if (!isAOEBlast)
        {
            attackPos += attackDir * 1.0f;
        }

        // 4. HIGH-DENSITY PHYSICS SWEEP (INCLUDES TRIGGERS & CHILD HITBOXES):
        Collider2D[] highDensityBuffer = new Collider2D[250];
        ContactFilter2D combatLayerFilter = new ContactFilter2D().NoFilter();
        combatLayerFilter.SetLayerMask(enemyLayer);
        combatLayerFilter.useLayerMask = true;
        combatLayerFilter.useTriggers = true;

        int totalCollidersFound = Physics2D.OverlapCircle(attackPos, currentRange, combatLayerFilter, highDensityBuffer);

        List<MonoBehaviour> victimsThisFrame = new List<MonoBehaviour>();
        HashSet<Health> damagedEnemiesThisSwing = new HashSet<Health>();
        int hitSuccessCount = 0;

        for (int i = 0; i < totalCollidersFound; i++)
        {
            Collider2D enemy = highDensityBuffer[i];
            if (enemy == null || enemy.gameObject == this.gameObject) continue;

            // Check self, children, AND parent so child Hitbox colliders always find the enemy's Health script
            Health enemyHealth = enemy.GetComponent<Health>()
                ?? enemy.GetComponentInChildren<Health>()
                ?? enemy.GetComponentInParent<Health>();

            if (enemyHealth == null || damagedEnemiesThisSwing.Contains(enemyHealth)) continue;
            damagedEnemiesThisSwing.Add(enemyHealth);

            bool isTargetAlreadyDead = enemyHealth.currentHealth <= 0;

            Vector2 dir = ((Vector2)enemyHealth.transform.position - (Vector2)transform.position).normalized;
            Vector2 resultingForce = dir * knockbackForce;

            if (!isAOEBlast && !isFinisher)
            {
                Vector2 pullVector = (attackPos - (Vector2)enemyHealth.transform.position).normalized;
                resultingForce = (dir + pullVector * 0.8f).normalized * knockbackForce;
            }

            try
            {
                if (!isTargetAlreadyDead)
                {
                    enemyHealth.TakeDamage(damage, transform.position, resultingForce, myNativeAnimator, rb);
                    hitSuccessCount++;
                    victimsThisFrame.Add(enemyHealth);
                }
            }
            catch (System.Exception combatException)
            {
                Debug.LogWarning($"[SWAP SHIELD]: Intercepted an error inside enemy TakeDamage. Error: {combatException.Message}");
                if (!isTargetAlreadyDead)
                {
                    hitSuccessCount++;
                    victimsThisFrame.Add(enemyHealth);
                }
            }

            if (SoundManager.Instance != null)
            {
                if (attackSoundClips != null && attackSoundClips.Count > 0)
                {
                    int randomIndex = Random.Range(0, attackSoundClips.Count);
                    AudioClip chosenClip = attackSoundClips[randomIndex];
                    if (chosenClip != null) SoundManager.Instance.PlaySFX(chosenClip, 0.7f, Random.Range(-0.05f, 0.05f));
                }
                else if (defaultHitImpactClip != null)
                {
                    SoundManager.Instance.PlaySFX(defaultHitImpactClip, 0.7f, 0.02f);
                }
            }
        }    

        // Process freeze-frame hitstop mechanics on successful connections
        if (victimsThisFrame.Count > 0 && HitLagManager.Instance != null)
        {
            bool useHeavyFreeze = isFinisher || isExecutingMusouSpecial;
           
float hitStopDuration = useHeavyFreeze ? HitLagManager.Instance.heavyHitLagDuration : HitLagManager.Instance.standardHitLagDuration;
            Vector2 combinedStructuralKnockback = attackDir * (useHeavyFreeze ? 14f : 5f);
            if (myNativeAnimator != null)
            {
                HitLagManager.Instance.TriggerBasaraHitLag(myNativeAnimator, rb, victimsThisFrame, hitStopDuration, combinedStructuralKnockback);
            }
        }
        if (victimsThisFrame.Count > 0 && ComboCounter.Instance != null)
        {
            ComboCounter.Instance.AddHit(victimsThisFrame.Count);
        }
        if (hitSuccessCount > 0)
        {
            float totalEnergyEarned = hitSuccessCount * 1.5f;
            GainMusouEnergy(totalEnergyEarned);
        }
    }
    private System.Collections.IEnumerator DelayedHitScanRoutine(ComboState attackSnapshot, bool isHeavyAttack)
    {
        // =========================================================================
        // 🟢 MUSOU FLURRY DELAY GATE:
        // =========================================================================
        if (isExecutingMusouSpecial)
        {
           
            yield return new WaitForSeconds(0.12f);

            
            yield break; // Exit out of the coroutine safely
        }
        else if (isHeavyAttack)
        {
            yield return new WaitForSeconds(0.24f);
        }
        else
        {
            yield return new WaitForSeconds(0.14f);
        }

        // Standard baseline light/charge combo tracks fall through here smoothly
        CheckForHitWithSnapshot(attackSnapshot);
    }

    public void CheckForHitWithSnapshot(ComboState attackSnapshot)
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
            if (playerController == null) playerController = GetComponentInParent<PlayerController>();
        }

        // 1. Evaluate whether this attack uses a specialized AOE blast zone
        bool isAOEBlast = IsCurrentAttackConfiguredAsAOE(attackSnapshot);
        float currentRange = attackRange;

        // Pull individual customized hit radius settings from fields if AOE is toggled on
        if (isAOEBlast)
        {
            currentRange = GetCustomAOEHitboxRadius(attackSnapshot, attackRange);
        }

        LayerMask enemyLayer = LayerMask.GetMask("Enemy");

        // 2. Resolve tracking directions for the overlap scanning center
        Vector2 attackDir = Vector2.right;
        if (playerController != null && playerController.lastLookDir != Vector2.zero)
        {
            attackDir = playerController.lastLookDir.normalized;
        }
        else
        {
            attackDir = (transform.localScale.x > 0) ? Vector2.right : Vector2.left;
        }

        // Centered bursts occur directly over the player; standard cuts shift outward
        Vector2 attackPos = (Vector2)transform.position;
        if (!isAOEBlast)
        {
            attackPos += attackDir * 1.0f;
        }

        // 3. Sweep the physics layer purely to count targets caught in the zone
        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPos, currentRange, enemyLayer);
        int hitSuccessCount = 0;

        foreach (Collider2D enemy in hits)
        {
            if (enemy == null || enemy.gameObject == this.gameObject) continue;

            Health enemyHealth = enemy.GetComponent<Health>();
            if (enemyHealth == null) enemyHealth = enemy.GetComponentInChildren<Health>();

            // FILTER: Simply verify the target is valid and alive without dealing damage
            if (enemyHealth == null || enemyHealth.currentHealth <= 0) continue;

            hitSuccessCount++;
        }

        // 4. 🔥 THE FUEL INJECTION GATE:
        // Only rewards energy points to your Musou gauge based on enemy crowd density
        if (hitSuccessCount > 0)
        {
            float totalEnergyEarned = hitSuccessCount * 1.5f;
            GainMusouEnergy(totalEnergyEarned);
        }
    }

    // 🟢 CHANGED: Swapped to OnDrawGizmos so the radius circles are ALWAYS visible in the Scene view!
    private void OnDrawGizmos()
    {
        // EDITOR AUTOMATIC REFERENCING:
        // If the game isn't running, pull the component dynamically so the editor doesn't crash
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>() ?? GetComponentInParent<PlayerController>();
        }

        // Baseline fallback heading vector if the game isn't currently active
        Vector2 attackDir = Vector2.right;
        if (playerController != null && playerController.lastLookDir != Vector2.zero)
        {
            attackDir = playerController.lastLookDir.normalized;
        }
        else
        {
            attackDir = (transform.localScale.x > 0) ? Vector2.right : Vector2.left;
        }

        // 1. Draw your primary attack range sphere wireframe
        Gizmos.color = Color.red;
        Vector2 attackPos = (Vector2)transform.position;
        bool isAOEBlast = IsCurrentAttackConfiguredAsAOE(currentComboState);

        if (!isAOEBlast)
        {
            attackPos += attackDir * 1.0f; // Push small forward attacks into the enemy pack
        }

        // If the game isn't active, default to using 'attackRange' directly as a preview baseline
        float finalRange = isAOEBlast ? GetCustomAOEHitboxRadius(currentComboState, attackRange) : attackRange;
        Gizmos.DrawWireSphere(attackPos, finalRange);

        // 2. 🔥 THE PERMANENT MUSOU PREVIEW AURERING:
        // This draws a faint, semi-transparent golden circle around your player character model at all times!
        if (musouIsAOE)
        {
            Gizmos.color = new Color(1f, 0.85f, 0f, 0.5f); // Solid Golden Musou Aura
            Gizmos.DrawWireSphere((Vector2)transform.position, musouAOERadius);
        }
    }

    private void ProcessLowHealthPassiveGain()
    {
        // Don't add juice if the ultimate is currently executing or if maximum cap is cleared
        if (isExecutingMusouSpecial || currentMusouEnergy >= maxMusouEnergy) return;

        // Lazy-load reference to your player's separate health matrix file component
        if (cachedPlayerHealth == null)
        {
            cachedPlayerHealth = GetComponent<PlayerHealth>();
            if (cachedPlayerHealth == null) cachedPlayerHealth = GetComponentInChildren<PlayerHealth>();
        }

        if (cachedPlayerHealth != null)
        {
            // Assuming your PlayerHealth script exposes currentHealth and maxHealth values:
            float maxHealthValue = Mathf.Max(cachedPlayerHealth.maxHealth, 1f);
            float currentHealthPct = (float)cachedPlayerHealth.currentHealth / maxHealthValue;

            // Check if the current safety margins have dipped below your slider cap threshold
            if (currentHealthPct <= passiveRegenHealthThreshold && cachedPlayerHealth.currentHealth > 0)
            {
                // Multiply our parameter by DeltaTime to maintain consistent growth across framerates
                float frameEnergyRegen = passiveRegenEnergyPerSecond * Time.deltaTime;
                GainMusouEnergy(frameEnergyRegen);
            }
        }
    }

    // 🔥 THE DAMAGE INJECTION RECEIVER INTERFACE:
    // Call this public method directly from your PlayerHealth script inside its TakeDamage routines!
    public void NotifyPlayerTookDamage()
    {
        // Block energy generation from getting hit if the player is currently executing their ultimate fury
        if (isExecutingMusouSpecial) return;

        GainMusouEnergy(musouGainPerHitTaken);
    }

    // 🔥 THE EDITOR HOT-RELOAD LINK:
    // This special Unity hook triggers automatically the exact millisecond you change any 
    // variables inside your Inspector panel, ensuring real-time UI stretching updates!
    private void OnValidate()
    {
        // Safety lock to prevent executing editor checks when the application isn't physically running
        if (!Application.isPlaying) return;

        // Forcefully re-pull profile stats in case you modified the ScriptableObject values directly
        if (selectedCharacterProfile != null)
        {
            maxMusouEnergy = selectedCharacterProfile.maxMusouCapacity;
        }

        // Instantly force your canvas elements to re-evaluate their width dimensions
        UpdateMusouUI();
    }


    private IEnumerator SmoothLungeMovementCo(bool isHeavyFinisher)
    {
        if (rb == null) yield break;

        // 🟢 2D VECTOR CALCULATION:
        // Read the complete direction vector from your player controller tracking system
        Vector2 lungeDirection = Vector2.zero;

        if (playerController != null && playerController.lastLookDir != Vector2.zero)
        {
            // Normalize the vector so diagonal lunges don't accidentally move faster than straight ones
            lungeDirection = playerController.lastLookDir.normalized;
        }
        else
        {
            // Fallback: If no directional data is cached, default along your horizontal transform scale axis
            float fallbackX = transform.localScale.x > 0f ? 1f : -1f;
            lungeDirection = new Vector2(fallbackX, 0f);
        }

        // Pull your speed parameters directly from your custom Inspector properties
        float targetSpeed = isHeavyFinisher ? heavyLungeSpeed : lightLungeSpeed;
        float remainingDuration = lungeActiveDuration;

        // Drive the physical velocity tracking loop across frames
        while (remainingDuration > 0f)
        {
            remainingDuration -= Time.deltaTime;

            // Overwrite both horizontal and vertical axes to apply a clean directional punch
            rb.linearVelocity = lungeDirection * targetSpeed;

            yield return null;
        }

        // Cleanly stop all momentum when the lunge timer expires
        rb.linearVelocity = Vector2.zero;
        activeLungeRoutine = null;
    }

    private bool IsCurrentAttackConfiguredAsAOE(ComboState attackSnapshot)
    {
        // 🟢 MUSOU AOE GATELINE:
        // Force the check true if the player is executing an ultimate and has checked the box!
        if (isExecutingMusouSpecial) return musouIsAOE;

        if (attackSnapshot == ComboState.Attack5) return true;

        switch (attackSnapshot)
        {
            case ComboState.Charge1: return charge1IsAOE;
            case ComboState.Charge2: return charge2IsAOE;
            case ComboState.Charge3: return charge3IsAOE;
            case ComboState.Charge4: return charge4IsAOE;
            default: return false;
        }
    }

    private float GetCustomAOEHitboxRadius(ComboState attackSnapshot, float fallbackBaselineRadius)
    {
        // =========================================================================
        // 🟢 ABSOLUTE RADIUS ENFORCEMENT GATEWAY:
        // =========================================================================
        // If the ultimate state flag is active, immediately return your custom 
        // large slider bounds, completely ignoring lower state snapshot variations!
        if (isExecutingMusouSpecial)
        {
            return musouAOERadius;
        }

        switch (attackSnapshot)
        {
            case ComboState.Charge1: return charge1AOERadius;
            case ComboState.Charge2: return charge2AOERadius;
            case ComboState.Charge3: return charge3AOERadius;
            case ComboState.Charge4: return charge4AOERadius;
            case ComboState.Attack5: return fallbackBaselineRadius * finisherRangeMultiplier;
            default: return fallbackBaselineRadius;
        }
    }

    private bool ShouldFireProjectileForCurrentAttack()
    {
        if (isExecutingMusouSpecial) return musouIsProjectile;

        ComboState effectiveState = (currentComboState != ComboState.None) ? currentComboState : activeStrikeSnapshot;

        bool shouldFire = false;
        switch (effectiveState)
        {
            case ComboState.Charge1: shouldFire = charge1IsProjectile; break;
            case ComboState.Charge2: shouldFire = charge2IsProjectile; break;
            case ComboState.Charge3: shouldFire = charge3IsProjectile; break;
            case ComboState.Charge4: shouldFire = charge4IsProjectile; break;
        }

        if (effectiveState >= ComboState.Charge3)
        {
            Debug.Log($"<color=magenta>[CHARGE PROJECTILE CHECK]:</color> State={effectiveState} | ShouldFire={shouldFire} | Prefab={(chargeProjectilePrefab != null ? chargeProjectilePrefab.name : (musouProjectilePrefab != null ? musouProjectilePrefab.name : "NONE"))}");
        }

        return shouldFire;
    }


    private void FireProjectileVolley(GameObject prefabToSpawn, int count, float arcAngle, float separation, float speed, float damageValue, float knockbackValue)
    {
        Vector2 baselineLookDir = (playerController != null && playerController.lastLookDir != Vector2.zero)
            ? playerController.lastLookDir.normalized
            : ((transform.localScale.x > 0f) ? Vector2.right : Vector2.left);

        Vector3 baseFirePos = (Vector3)transform.position + (Vector3.up * 0.5f) + ((Vector3)baselineLookDir * 0.5f);
        Vector3 perpendicularSideVector = new Vector3(-baselineLookDir.y, baselineLookDir.x, 0f).normalized;

        float baseCenterAngle = Mathf.Atan2(baselineLookDir.y, baselineLookDir.x) * Mathf.Rad2Deg;
        int totalShots = Mathf.Max(1, count);

        for (int i = 0; i < totalShots; i++)
        {
            float currentModifierAngle = 0f;
            float currentPositionOffsetFactor = 0f;

            if (totalShots > 1)
            {
                float fractionFactor = (float)i / (totalShots - 1);
                currentModifierAngle = (fractionFactor * arcAngle) - (arcAngle * 0.5f);
                currentPositionOffsetFactor = (fractionFactor * (totalShots - 1) * separation) - (((totalShots - 1) * separation) * 0.5f);
            }

            float targetFinalAngle = baseCenterAngle + currentModifierAngle;
            Quaternion targetRotation = Quaternion.Euler(0, 0, targetFinalAngle);

            Vector3 individualSpawnPoint = baseFirePos + (perpendicularSideVector * currentPositionOffsetFactor);
            individualSpawnPoint.z = -1f;

            float rad = targetFinalAngle * Mathf.Deg2Rad;
            Vector2 individualProjVectorDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;

            GameObject projectileInstance = null;
            if (prefabToSpawn != null)
            {
                projectileInstance = Instantiate(prefabToSpawn, individualSpawnPoint, targetRotation);
            }

            if (projectileInstance == null)
            {
                projectileInstance = new GameObject("Runtime_Projectile_Fallback");
                projectileInstance.transform.position = individualSpawnPoint;
                projectileInstance.transform.rotation = targetRotation;

                SpriteRenderer sr = projectileInstance.AddComponent<SpriteRenderer>();
                sr.color = Color.cyan;
                sr.sortingLayerName = "Foreground";
                sr.sortingOrder = 20;
                sr.sprite = Texture2D.whiteTexture != null ? Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)) : null;

                projectileInstance.AddComponent<BoxCollider2D>().isTrigger = true;
                projectileInstance.AddComponent<Rigidbody2D>().gravityScale = 0f;
            }

            // Apply custom damage & knockback stats to the spawned projectile
            MusouProjectile mProj = projectileInstance.GetComponent<MusouProjectile>();
            if (mProj == null) mProj = projectileInstance.AddComponent<MusouProjectile>();
            mProj.damage = damageValue;
            mProj.knockbackForce = knockbackValue;

            Rigidbody2D projRb = projectileInstance.GetComponent<Rigidbody2D>();
            if (projRb != null)
            {
                projRb.bodyType = RigidbodyType2D.Kinematic;

                projRb.linearVelocity = individualProjVectorDir * speed;
                projRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }
        }

        if (SoundManager.Instance != null && attackSoundClips != null && attackSoundClips.Count > 0)
        {
            int randomIndex = Random.Range(0, attackSoundClips.Count);
            AudioClip chosenClip = attackSoundClips[randomIndex];
            if (chosenClip != null) SoundManager.Instance.PlaySFX(chosenClip, 0.7f, Random.Range(-0.05f, 0.05f));
        }
    }

    private float CalculateAttackDamage(ComboState state)
    {
        // Base scaling: 100 Attack Power = 10 base damage (250 Attack Power = 25 base damage)
        float baseStrikeDamage = currentAttackPower * 0.10f;

        if (isExecutingMusouSpecial)
        {
            return baseStrikeDamage * 1.5f; // 150% power for Musou hits (15 dmg at 100 Atk)
        }

        switch (state)
        {
            case ComboState.Attack1:
            case ComboState.Attack2:
                return baseStrikeDamage * 1.0f; // 100% power (10 dmg at 100 Atk)
            case ComboState.Attack3:
            case ComboState.Attack4:
                return baseStrikeDamage * 1.15f; // 115% power
            case ComboState.Attack5:
                return baseStrikeDamage * 1.35f; // 135% power for Combo Finisher
            case ComboState.Charge1:
                return baseStrikeDamage * 1.25f; // 125% power
            case ComboState.Charge2:
                return baseStrikeDamage * 1.4f;  // 140% power
            case ComboState.Charge3:
                return baseStrikeDamage * 1.6f;  // 160% power
            case ComboState.Charge4:
                return baseStrikeDamage * 1.8f;  // 180% power
            case ComboState.Charge5:
                return baseStrikeDamage * 2.0f;  // 200% power for heavy Charge 5
            default:
                return baseStrikeDamage;
        }
    }

    // Add inside PlayerCombo.cs:
    public void PermanentAttackUpgrade(float boostAmount, float maxAttackCap = 250f)
    {
        if (selectedCharacterProfile != null)
        {
            selectedCharacterProfile.permanentAttackBonus = Mathf.Min(selectedCharacterProfile.permanentAttackBonus + boostAmount, maxAttackCap);
            currentAttackPower = selectedCharacterProfile.attackPower;
        }
        else
        {
            currentAttackPower = Mathf.Min(currentAttackPower + boostAmount, maxAttackCap);
        }

        Debug.Log($"<color=#FF4500>[ATTACK UP]:</color> Attack Power increased to {currentAttackPower}!");
    }


}