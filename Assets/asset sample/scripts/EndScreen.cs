using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// WHAT THIS FILE IS
// The panel that appears when a battle ends. It shows a "Victory" or "Defeat"
// title and a Retry button that starts the battle over.
//
// HOW TO USE IT
// Build a panel in your Canvas (a title Text and a Button inside it), add this
// script to the panel, drag the Text and Button into the fields below, then
// drag the panel into the "End Screen" field on Battle System.
// It can start either visible or hidden in the scene: Battle System hides it
// when the battle begins.
public class EndScreen : MonoBehaviour
{
    // The big text in the middle of the panel ("Victory!" / "Defeat").
    public Text titleText;

    // The button that restarts the battle. Your card loadout is kept.
    public Button retryButton;

    // Optional: a button that goes back to the Loadout scene, to change the cards
    // before trying again. Leave it empty if you don't want one.
    public Button loadoutButton;

    // The name of the Loadout scene. It must be in File > Build Profiles > Scene List.
    public string loadoutSceneName = "LoadoutScene";

    // What the title says. Change these in the Inspector.
    public string victoryText = "승리!";
    public string defeatText = "패배...";

    // Awake() runs once, the first time this object becomes active.
    void Awake()
    {
        // Run Restart() whenever the Retry button is clicked.
        if (retryButton != null)
            retryButton.onClick.AddListener(Restart);

        // Run OpenLoadout() whenever the loadout button is clicked (if there is one).
        if (loadoutButton != null)
            loadoutButton.onClick.AddListener(OpenLoadout);
    }

    // Shows the panel with the right title.
    public void Show(bool playerWon)
    {
        gameObject.SetActive(true);

        // "a ? b : c" means "if a then b, else c".
        if (titleText != null)
            titleText.text = playerWon ? victoryText : defeatText;
    }

    // Hides the panel.
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // Goes back to the Loadout scene so the player can change their cards.
    void OpenLoadout()
    {
        SceneManager.LoadScene(loadoutSceneName);
    }

    // Restarts the battle by loading the current scene again.
    // Everything (HP, decks, units) is rebuilt from scratch, exactly like
    // pressing Play for the first time.
    void Restart()
    {
        Scene current = SceneManager.GetActiveScene();
        SceneManager.LoadScene(current.name);
    }
}