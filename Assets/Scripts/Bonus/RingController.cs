using UnityEngine;
using UnityEngine.Events; // Necessário para usar o UnityEvent

public class RingController : MonoBehaviour
{
    [Header("Configuração da Sequência")]
    [Tooltip("Arraste o próximo anel da sequência para este campo.")]
    public GameObject nextRing;

    [Header("Eventos")]
    [Tooltip("Este evento é disparado quando o jogador coleta o anel.")]
    public UnityEvent onRingCollected;

    private void Awake()
    {
        // Garante que o anel não comece com um collider de trigger desativado
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Verifica se o objeto que entrou no trigger é o jogador (usando a tag "Player")
        if (other.CompareTag("Player"))
        {
            CollectRing();
        }
    }

    private void CollectRing()
    {
        // 1. Dispara o evento para quem estiver "ouvindo" (como o dinossauro)
        // O '?' é uma checagem para evitar erro se o evento estiver vazio.
        onRingCollected?.Invoke();

        // 2. Ativa o próximo anel na sequência, se houver um.
        if (nextRing != null)
        {
            nextRing.SetActive(true);
        }

        // 3. Desativa o anel atual para que ele "suma".
        // Usar SetActive(false) é melhor que Destroy() caso queira reiniciar o percurso.
        gameObject.SetActive(false);
    }
}