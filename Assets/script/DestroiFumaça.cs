using UnityEngine;

public class DestroiFumaça : MonoBehaviour
{
    public float tempoParaDestruir = 1f;

    void Start()
    {
        // Destrói o objeto atual após o tempo definido
        Destroy(gameObject, tempoParaDestruir);
    }
}
