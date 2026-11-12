using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// WHAT THIS FILE IS
// The panel that appears when a battle ends. It shows a "Victory" or "Defeat"
// title and a Retry button that starts the battle over. With stages, a win can
// also show a Next button that goes on to the next stage.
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

    // Optional: a "다음 전투" button that goes on to the next stage. It only
    // appears after a WIN when Battle System has another stage left.
    public Button nextButton;

    // The name of the Loadout scene. It must be in File > Build Profiles > Scene List.
    public string loadoutSceneName = "LoadoutScene";

    // What the title says. Change these in the Inspector.
    public string victoryText = "승리!";
    public string defeatText = "패배...";
    public string allClearText = "모든 스테이지 클리어!";

    // Awake() runs once, the first time this object becomes active.
    void Awake()
    {
        // Run Restart() whenever the Retry button is clicked.
        if (retryButton != null)
            retryButton.onClick.AddListener(Restart);

        // Run OpenLoadout() whenever the loadout button is clicked (if there is one).
        if (loadoutButton != null)
            loadoutButton.onClick.AddListener(OpenLoadout);

        // Run NextStage() whenever the Next button is clicked (if there is one).
        if (nextButton != null)
            nextButton.onClick.AddListener(NextStage);
    }

    // Shows the panel with the right title.
    //   playerWon    = true for a win, false for a loss
    //   hasNextStage = true if there is another stage to go on to
    //   allCleared   = true if the LAST stage was just won
    // (The "= false" parts are default values: callers may leave them out.)
    public void Show(bool playerWon, bool hasNextStage = false, bool allCleared = false)
    {
        gameObject.SetActive(true);

        // "a ? b : c" means "if a then b, else c".
        if (titleText != null)
        {
            if (allCleared)
                titleText.text = allClearText;
            else
                titleText.text = playerWon ? victoryText : defeatText;
        }

        // The Next button only shows after a win with a stage still to go.
        if (nextButton != null)
            nextButton.gameObject.SetActive(playerWon && hasNextStage);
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

    // Moves on to the next stage and loads the battle again. Battle System reads
    // the new stage number from StageMemory when the scene starts.
    void NextStage()
    {
        StageMemory.Advance();
        Restart();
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