//using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Menu : MonoBehaviour
{
    public GameObject creditos, menu;

    private int opcaoSelecionada;
    public GameObject[] botoes;

    [SerializeField]private enum Tela
    {
        Menu,
        Creditos
    }

    private Tela telaAtual;

    void Start()
    {
        
        creditos.SetActive(false);
        menu.SetActive(true);

        telaAtual = Tela.Menu;

        Cursor.visible = false;
    }

    void Update()
    {
        switch (telaAtual)
        {
            case Tela.Menu:
                AtualizarMenu();
                break;

            case Tela.Creditos:
                AtualizarCreditos();
                print("fui para creditos");
                break;
        }
        AtualizarCor();
    }
    void AtualizarCor()
    {
        for(int i = 0; i < botoes.Length; i++)
        {
            botoes[i].GetComponent<Image>().color = Color.gray;
        }

        botoes[opcaoSelecionada].GetComponent<Image>().color = Color.white;
    }

    void AtualizarMenu()
    {
        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            opcaoSelecionada++;
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            opcaoSelecionada--;
        }

        opcaoSelecionada = Mathf.Clamp(opcaoSelecionada, 0, 2);

        if (Input.GetKeyDown(KeyCode.Z))
        {
            switch (opcaoSelecionada)
            {
                case 0:
                    iniciar();
                    break;

                case 1:
                    telaCreditos();

                    break;

                case 2:
                    sair();
                    break;
            }
        }
    }

    void AtualizarCreditos()
    {
        opcaoSelecionada = 3;

        if (Input.GetKeyDown(KeyCode.Z))
        {
            switch (opcaoSelecionada)
            {
                case 3:
                    voltar();
                    break;
            }
        }
    }

    public void telaCreditos()
    {
        telaAtual = Tela.Creditos;

        menu.SetActive(false);
        creditos.SetActive(true);
        Debug.Log("Créditos");
    }

    public void voltar()
    {
        telaAtual = Tela.Menu;

        creditos.SetActive(false);
        menu.SetActive(true);
    }

    public void iniciar()
    {
        SceneManager.LoadScene(3);
        Debug.Log("Iniciar");
    }

    public void sair()
    {
        Application.Quit();

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
