using Fusion;
using UnityEngine;

// Câmera que segue o personagem controlado por ESTE computador.
// Como o personagem é criado pela rede depois que a cena carrega,
// a câmera procura o alvo a cada frame até encontrá-lo.
// Mantém os mesmos campos do Inspector que você já tinha.
public class Cameraflow : MonoBehaviour
{
    public float xMargin = 0f;   // distância em X que o jogador pode andar antes da câmera seguir
    public float yMargin = 2f;   // distância em Y que o jogador pode andar antes da câmera seguir
    public float xSmooth = 4f;   // suavidade do movimento em X
    public float ySmooth = 4f;   // suavidade do movimento em Y
    public Vector2 maxXAndY = new Vector2(200f, 5f);
    public Vector2 minXAndY = new Vector2(0f, 0f);

    private Transform alvo;

    // Procura o personagem que ESTE computador controla
    private void ProcurarAlvo()
    {
        foreach (Player p in FindObjectsByType<Player>(FindObjectsSortMode.None))
        {
            if (p.Object != null && p.Object.IsValid && p.Object.HasInputAuthority)
            {
                alvo = p.transform;
                return;
            }
        }
    }

    void LateUpdate()
    {
        if (alvo == null)
        {
            ProcurarAlvo();
            if (alvo == null) return; // ainda não nasceu: espera
        }

        float targetX = transform.position.x;
        float targetY = transform.position.y;

        if (Mathf.Abs(transform.position.x - alvo.position.x) > xMargin)
            targetX = Mathf.Lerp(transform.position.x, alvo.position.x, xSmooth * Time.deltaTime);

        if (Mathf.Abs(transform.position.y - alvo.position.y) > yMargin)
            targetY = Mathf.Lerp(transform.position.y, alvo.position.y, ySmooth * Time.deltaTime);

        targetX = Mathf.Clamp(targetX, minXAndY.x, maxXAndY.x);
        targetY = Mathf.Clamp(targetY, minXAndY.y, maxXAndY.y);

        transform.position = new Vector3(targetX, targetY, transform.position.z);
    }
}