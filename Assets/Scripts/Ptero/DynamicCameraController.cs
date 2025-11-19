using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Controla a câmera para seguir e rotacionar suavemente com o jogador,
/// aplicando efeitos dinâmicos de FOV e distorção de lente baseados na velocidade.
/// </summary>
public class DynamicCameraController : MonoBehaviour
{

    public DinosaurController playerController; // Arraste o objeto do jogador aqui
    public Volume globalVolume; // Arraste o seu Global Volume GameObject aqui


    public Vector3 offset = new Vector3(0, 3, -8);
    public float positionDamping = 0.125f; // Suavização da posição (valores menores = mais rápido)
    public float rotationDamping = 0.1f;   // Suavização da rotação (valores menores = mais rápido)

    [Header("Efeitos de Velocidade")]
    public float fovBoost = 20f; // Aumento do FOV na velocidade máxima
    public float fovChangeSpeed = 4f;
    public float distortionBoost = -30f; // Distorção de lente na velocidade máxima
    public float distortionChangeSpeed = 5f;

    // Variáveis privadas
    private Camera mainCamera;
    private float baseFov;
    private LensDistortion lensDistortionLayer;
    private Vector3 cameraVelocity = Vector3.zero; // Necessário para o SmoothDamp

    void Start()
    {
        mainCamera = GetComponent<Camera>();
        baseFov = mainCamera.fieldOfView;

        if (globalVolume != null)
        {
            globalVolume.profile.TryGet(out lensDistortionLayer);
        }
    }

    // Usamos LateUpdate para garantir que a câmera se mova depois que o jogador já se moveu.
    // Isso previne tremores (jitter).
    void LateUpdate()
    {
        if (playerController == null) return;

        HandleCameraFollowAndRotation();
        HandleSpeedEffects();
    }

    private void HandleCameraFollowAndRotation()
    {
        // --- LÓGICA DE POSIÇÃO ---
        // Calcula a posição desejada aplicando a rotação do jogador ao offset.
        // Isso garante que a câmera fique sempre "atrás" do jogador, não importa para onde ele vire. [1]
        Vector3 desiredPosition = playerController.transform.position + (playerController.transform.rotation * offset);

        // Suaviza o movimento da câmera em direção à posição desejada usando SmoothDamp.
        // É mais estável e independente da taxa de quadros do que o Lerp para movimento. [2, 3]
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref cameraVelocity, positionDamping);

        // --- LÓGICA DE ROTAÇÃO ---
        // Calcula a direção da câmera para o jogador.
        Vector3 directionToTarget = playerController.transform.position - transform.position;

        // Cria a rotação desejada. A câmera deve olhar para o jogador, mas usar o "eixo para cima" (up) do jogador.
        // Isso faz com que a câmera herde a rotação de rolamento (pirueta) do dinossauro.
        Quaternion desiredRotation = Quaternion.LookRotation(directionToTarget, playerController.transform.up);

        // Suaviza a rotação da câmera usando Slerp para um movimento angular natural e constante. [4, 5]
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationDamping);
    }

    private void HandleSpeedEffects()
    {
        if (lensDistortionLayer == null) return;

        // Calcula a "porcentagem" da velocidade atual (0 a 1)
        float normalizedSpeed = Mathf.InverseLerp(playerController.minSpeed, playerController.maxSpeed, playerController.CurrentSpeed);

        // --- Efeito de FOV ---
        float targetFov = baseFov + (fovBoost * normalizedSpeed);
        mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, targetFov, Time.deltaTime * fovChangeSpeed);

        // --- Efeito de Distorção de Lente ---
        float targetDistortion = distortionBoost * normalizedSpeed;
        lensDistortionLayer.intensity.value = Mathf.Lerp(lensDistortionLayer.intensity.value, targetDistortion, Time.deltaTime * distortionChangeSpeed);
    }
}