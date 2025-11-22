using System.Collections;
using UnityEngine;
using UnityEngine.UI; // Necess�rio para interagir com a UI Image

public class FallRespawn : MonoBehaviour
{
    [Header("Configura��es de Respawn")]
    [SerializeField] private float fallThreshold = -5f;
    [SerializeField] private Vector3 respawnPoint = new Vector3(0, 80, 0);

    [Header("Configura��es do Fade")]
    [Tooltip("A imagem de UI que cobrir� a tela. Geralmente um painel preto.")]
    [SerializeField] private Image fadeImage;
    [Tooltip("A velocidade do fade in e fade out em segundos.")]
    [SerializeField] private float fadeDuration = 1.0f;

    private bool isRespawning = false;

    void Update()
    {
        // Verifica se o objeto caiu abaixo da altitude limite e se j� n�o est� em processo de respawn
        if (transform.position.y <= fallThreshold && !isRespawning)
        {
            StartCoroutine(RespawnSequence());
        }
    }

    private IEnumerator RespawnSequence()
    {
        isRespawning = true;

        // 1. Fade In (a tela fica preta)
        yield return StartCoroutine(Fade(1f)); // Vai para 100% de alpha

        // 2. Teleporta o personagem
        // Mantemos a posi��o Z original para n�o mov�-lo para frente/tr�s inesperadamente
        transform.position = new Vector3(respawnPoint.x, respawnPoint.y, transform.position.z);
        transform.rotation = Quaternion.Euler(0, 0, 0);
        
        // Se seu personagem usa um Rigidbody, � uma boa pr�tica zerar a velocidade tamb�m
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Pequena pausa opcional com a tela preta
        yield return new WaitForSeconds(0.2f);

        // 3. Fade Out (a tela volta ao normal)
        yield return StartCoroutine(Fade(0f)); // Vai para 0% de alpha

        isRespawning = false;
    }

    private IEnumerator Fade(float targetAlpha)
    {
        if (fadeImage == null)
        {
            Debug.LogError("A imagem de Fade n�o foi atribu�da no Inspector!");
            yield break; // Interrompe a corrotina se a imagem n�o existir
        }

        Color currentColor = fadeImage.color;
        float startAlpha = currentColor.a;
        float timer = 0f;

        while (timer < fadeDuration)
        {
            // Interpola linearmente o valor alpha ao longo do tempo
            float newAlpha = Mathf.Lerp(startAlpha, targetAlpha, timer / fadeDuration);
            fadeImage.color = new Color(currentColor.r, currentColor.g, currentColor.b, newAlpha);

            timer += Time.deltaTime;
            yield return null; // Espera at� o pr�ximo frame
        }

        // Garante que o alpha final seja exatamente o valor alvo
        fadeImage.color = new Color(currentColor.r, currentColor.g, currentColor.b, targetAlpha);
    }
}