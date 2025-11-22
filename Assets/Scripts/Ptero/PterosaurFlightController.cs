using UnityEngine;
using System.Collections;
using System.Collections.Generic;

using Windows.Kinect;
using Joint = Windows.Kinect.Joint;

public class DinosaurController : MonoBehaviour
{
    [Header("Referência de Animação")]
    public Animator animator; // ARRASTE O SEU ANIMATOR AQUI NO INSPECTOR

    [Header("Configurações de Voo (Comuns)")]
    [Tooltip("Velocidade base usada pelo PC e velocidade mínima do acelerador mobile.")]
    public float minSpeed = 20.0f;
    [Tooltip("Velocidade máxima ao mergulhar (PC) ou com acelerador no máximo (Mobile).")]
    public float maxSpeed = 60.0f;

    [Header("Configurações de Voo (PC - Momentum)")]
    [Tooltip("Velocidade de cruzeiro do PC.")]
    public float baseSpeed = 40.0f;
    public float momentumAccumulationRate = 1.5f;
    public float momentumDecayRate = 2.5f;

    [Header("Controles de PC (Torque)")]
    public float turnTorque = 50.0f;
    public float rollTorque = 75.0f;

    [Header("Configurações de Boost dos Anéis")]
    public float ringSpeedBoost = 5.0f;
    public float ringBoostDuration = 3.0f;

    [Header("Configurações de Kinect2")]
    public BodySourceView bodySourceView;
    
    private List<JointType> _joints = new List<JointType>
    {
        JointType.HandLeft,
        JointType.HandRight,
    };

    
    // --- Propriedades e variáveis privadas ---
    public float CurrentSpeed { get; private set; }
    private Rigidbody rb;
    private Coroutine activeBoostCoroutine;

    // Variáveis de PC
    private float targetSpeed;
    private float pitchInputPC, yawInputPC, rollInputPC;

    // Variáveis Mobile
    private float pitchInputMobile, yawInputMobile, rollInputMobile, throttleInputMobile;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        CurrentSpeed = baseSpeed;
        targetSpeed = baseSpeed;

        // Tenta pegar o animator automaticamente se esquecer de arrastar
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        HandleInputPC();
#endif
        // --- ANIMAÇÃO ---
        // Atualizamos a animação no Update visual para ficar suave
        UpdateAnimation();
    }

    void FixedUpdate()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        HandleMomentum();
        ApplyMovementPC();
        HandleSteeringPC();
#elif UNITY_ANDROID || UNITY_IOS
        ApplyMovementMobile(); 
        HandleSteeringMobile();
#endif
    }

    // --- LÓGICA DE ANIMAÇÃO (NOVA) ---
    private void UpdateAnimation()
    {
        if (animator == null) return;

        // 1. Detectar se está Planando ou Batendo Asas
        // O Dot Product compara a frente do dino com o vetor "Baixo".
        // > 0: O nariz aponta para baixo (Mergulho/Planar)
        // < 0: O nariz aponta para cima (Subida/Bater Asas)
        float diveFactor = Vector3.Dot(transform.forward, Vector3.down);

        // Se estiver apontando um pouco para baixo (> 0.1), ativamos o "Planar"
        bool isGliding = diveFactor > 0.1f;
        animator.SetBool("IsGliding", isGliding);

        // 2. Ajustar velocidade da animação de bater asas
        // Normalizamos a velocidade atual entre 0 e 1 baseada no min/max
        float animationSpeedInfo = Mathf.InverseLerp(minSpeed, maxSpeed, CurrentSpeed);
        // Opcional: Multiplica para que o bater de asas não fique super lento (min 0.8x, max 1.5x)
        float flapMultiplier = Mathf.Lerp(0.8f, 1.5f, animationSpeedInfo);

        animator.SetFloat("FlapSpeed", flapMultiplier);
    }

    // --- MÉTODOS DE CONTROLE PARA MOBILE ---

    public void OnLookInput(Vector2 input)
    {
        pitchInputMobile = input.y;
        yawInputMobile = input.x;
    }

    public void OnMoveInput(Vector2 input)
    {
        throttleInputMobile = input.y;
        rollInputMobile = input.x;
    }

    private void HandleSteeringMobile()
    {
        Vector3 torqueVector = new Vector3(
            pitchInputMobile * turnTorque,
            yawInputMobile * turnTorque,
            -rollInputMobile * rollTorque
        );
        rb.AddRelativeTorque(torqueVector * Time.fixedDeltaTime, ForceMode.Acceleration);
    }

    private void ApplyMovementMobile()
    {
        float normalizedThrottle = (throttleInputMobile + 1f) / 2f;
        float targetAnalogSpeed = Mathf.Lerp(minSpeed, maxSpeed, normalizedThrottle);
        CurrentSpeed = Mathf.Lerp(CurrentSpeed, targetAnalogSpeed, Time.fixedDeltaTime * momentumDecayRate);
        rb.linearVelocity = transform.forward * CurrentSpeed;
    }

    // --- MÉTODOS DE CONTROLE PARA PC ---

    private void HandleInputPC()
    {
        yawInputPC = Input.GetAxis("Horizontal");
        pitchInputPC = Input.GetAxis("Vertical");
        rollInputPC = 0f;
        if (Input.GetKey(KeyCode.E)) rollInputPC = -1f; else if (Input.GetKey(KeyCode.Q)) rollInputPC = 1f;
        
        //kinect input
        if (bodySourceView.data != null)
        {
            foreach (var body in bodySourceView.data)
            {
                // If no body, skip
                if (body == null)
                    continue;

                // If body isn't tracked
                if (body.IsTracked)
                {
                    int id = 0;

                    // Update joints
                    foreach (JointType _joint in _joints)
                    {
                        // Get new target position
                        Joint sourceJoint = body.Joints[_joint];
                        Vector3 targetPosition = new Vector3(sourceJoint.Position.X, sourceJoint.Position.Y,
                            sourceJoint.Position.Z);


                        Debug.Log("Target ID: " + id + " TrackingState: " + sourceJoint.TrackingState.ToString() +
                                  " Position: " + targetPosition);
                        id++;
                    }

                    if (body.Joints[_joints[0]].Position.Y < body.Joints[_joints[1]].Position.Y)
                    {

                        yawInputPC =  - Mathf.Abs( body.Joints[_joints[0]].Position.Y - body.Joints[_joints[1]].Position.Y);
                    }
                    
                    if (body.Joints[_joints[0]].Position.Y > body.Joints[_joints[1]].Position.Y)
                    {

                        yawInputPC =  Mathf.Abs( body.Joints[_joints[0]].Position.Y - body.Joints[_joints[1]].Position.Y);
                    }
                    
                    if (body.Joints[_joints[0]].Position.Y > 0 &&   body.Joints[_joints[1]].Position.Y > 0)
                    {
                         pitchInputPC =  Mathf.Abs( body.Joints[_joints[0]].Position.Y - body.Joints[_joints[1]].Position.Y);
                    }
                    
                    if (body.Joints[_joints[0]].Position.Y < 0 &&   body.Joints[_joints[1]].Position.Y < 0 )
                    { 
                        pitchInputPC =  - Mathf.Abs( body.Joints[_joints[0]].Position.Y - body.Joints[_joints[1]].Position.Y);
                    }

                }
            }
            rollInputPC = 0f;
        }

    }
    private void HandleSteeringPC()
    {
        Vector3 torqueVector = new Vector3(-pitchInputPC * turnTorque, yawInputPC * turnTorque, rollInputPC * rollTorque);
        rb.AddRelativeTorque(torqueVector * Time.fixedDeltaTime, ForceMode.Acceleration);
    }
    private void HandleMomentum()
    {
        float pitchFactor = Vector3.Dot(transform.forward, Vector3.down);
        float desiredSpeed = baseSpeed;
        if (pitchFactor > 0.1f)
        {
            desiredSpeed = maxSpeed;
            targetSpeed = Mathf.Lerp(targetSpeed, desiredSpeed, Time.fixedDeltaTime * momentumAccumulationRate);
        }
        else if (pitchFactor < -0.1f)
        {
            desiredSpeed = minSpeed;
            targetSpeed = Mathf.Lerp(targetSpeed, desiredSpeed, Time.fixedDeltaTime * 2.5f);
        }
        else
        {
            targetSpeed = Mathf.Lerp(targetSpeed, desiredSpeed, Time.fixedDeltaTime * momentumDecayRate);
        }
    }
    private void ApplyMovementPC()
    {
        CurrentSpeed = Mathf.Lerp(rb.linearVelocity.magnitude, targetSpeed, Time.fixedDeltaTime * 2f);
        rb.linearVelocity = transform.forward * CurrentSpeed;
    }

    // --- MÉTODOS COMUNS ---
    public void ApplyRingBoost()
    {
        if (activeBoostCoroutine != null) StopCoroutine(activeBoostCoroutine);
        activeBoostCoroutine = StartCoroutine(BoostCoroutine());
    }
    private IEnumerator BoostCoroutine()
    {
        float originalMaxSpeed = maxSpeed;
        float originalBaseSpeed = baseSpeed;
        float originalMinSpeed = minSpeed;
        maxSpeed += ringSpeedBoost;
        baseSpeed += ringSpeedBoost;
        minSpeed += ringSpeedBoost;
#if UNITY_EDITOR || UNITY_STANDALONE
        targetSpeed += ringSpeedBoost;
#endif
        yield return new WaitForSeconds(ringBoostDuration);
        maxSpeed = originalMaxSpeed;
        baseSpeed = originalBaseSpeed;
        minSpeed = originalMinSpeed;
        activeBoostCoroutine = null;
    }
}