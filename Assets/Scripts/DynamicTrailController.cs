using UnityEngine;


public class DynamicTrailController : MonoBehaviour
{

    public DinosaurController playerController; // Arraste o objeto do jogador aqui



    public float minTrailTime = 0.1f;


    public float maxTrailTime = 1.5f;

    // Componente TrailRenderer cacheado
    private TrailRenderer trailRenderer;

    void Awake()
    {
        // Pega a referência do componente TrailRenderer neste objeto
        trailRenderer = GetComponent<TrailRenderer>();
    }

    void Update()
    {
        if (playerController == null)
        {
            Debug.LogWarning("Referência do DinosaurController não definida no DynamicTrailController.");
            return;
        }

        // Calcula a "porcentagem" da velocidade atual dentro da faixa min/max
        // Isso retorna um valor entre 0 (na minSpeed) e 1 (na maxSpeed)
        float normalizedSpeed = Mathf.InverseLerp(playerController.minSpeed, playerController.maxSpeed, playerController.CurrentSpeed);

        // Usa a porcentagem para encontrar a duração correspondente do rastro
        float targetTrailTime = Mathf.Lerp(minTrailTime, maxTrailTime, normalizedSpeed);

        // Aplica a nova duração ao Trail Renderer
        trailRenderer.time = targetTrailTime;
    }
}