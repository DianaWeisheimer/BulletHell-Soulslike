using UnityEngine;

public class XPContainer : MonoBehaviour
{
    private int xpAmount = 10; // Quantidade de XP que este container concede

    public void Initialize(int amount)
    {
        xpAmount = amount;
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))
        {
            // Aqui você pode acessar o script do jogador e adicionar XP
            CharacterCore core = other.GetComponent<CharacterCore>();
            if(core != null)
            {
                core.character.stats.AddXP(xpAmount); // Adiciona XP ao jogador    
                Destroy(gameObject); // Destroi o container após conceder XP
            }
        }
    }
}
