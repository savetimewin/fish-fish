using Player;
using TMPro;
using UnityEngine;

/// <summary>
/// Simple UI bridge that mirrors the player's coin total into a TMP text field.
/// </summary>
public class CoinCounterUI : MonoBehaviour
{
    [SerializeField] private TMP_Text coinText;
    public PlayerController player;

    void Update()
    {
        coinText.SetText("x" + player.coins.ToString());
    }
}