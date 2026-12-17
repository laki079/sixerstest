using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// WHAT THIS FILE IS
// The panel that appears when a battle ends. It shows a "Victory" or "Defeat"
// title and a Retry button that ends the run and goes to the main menu. After
// winning a map battle it shows a "지도로" button back to the map. (With the
// older Stages list, a win can instead show a Next button for the next stage.)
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

    // The button that starts the whole game over: all progress forgotten, back
    // to the start of the map (like stopping and pressing Play again).
    public Button retryButton;

    // Optional: a "다음 전투" button that goes on to the next stage. It only
    // appears after a WIN when Battle System has another stage left.
    public Button nextButton;

    // Optional: a "지도로" button that goes back to the map. It only appears
    // after WINNING a battle that was started from the map (not the boss).
    public Button mapButton;

    // Optional: a "게임 종료" button that closes the game (see GameQuit).
    // It shows after every battle, won or lost.
    public Button exitButton;

    // Scene names. They must be in File > Build Profiles > Scene List.
    public string mapSceneName = "MapScene";

    // The scene Retry starts the new game in (used only when Menu Scene Name is empty).
    public string restartSceneName = "MapScene";

    // Retry (after a defeat, or after clearing the boss) ends the run and goes
    // to the main menu, where 시작 begins a new one. "" = straight to the
    // Restart Scene instead, like before.
    public string menuSceneName = "MainMenu";

    // DEV ONLY: after a TEST battle (see TestBattleMemory) the Retry button
    // becomes "다시 하기" (the same test again) and the map button becomes
    // "개발자 옵션으로" (back to this scene).
    public string devOptionsSceneName = "DevOptionsScene";
    public string testRetryText = "다시 하기";
    public string testBackText = "개발자 옵션으로";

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

        // Run NextStage() whenever the Next button is clicked (if there is one).
        if (nextButton != null)
            nextButton.onClick.AddListener(NextStage);

        // Run BackToMap() whenever the map button is clicked (if there is one).
        if (mapButton != null)
            mapButton.onClick.AddListener(BackToMap);

        // Run GameQuit.Quit() whenever the exit button is clicked (if there is one).
        if (exitButton != null)
            exitButton.onClick.AddListener(GameQuit.Quit);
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

        // DEV ONLY: a test battle shows only 다시 하기 and 개발자 옵션으로.
        if (TestBattleMemory.Active)
        {
            if (nextButton != null)
                nextButton.gameObject.SetActive(false);

            SetButton(retryButton, testRetryText);
            SetButton(mapButton, testBackText);
            return;
        }

        // Was this battle started from the map?
        bool fromMap = RunMemory.InMapBattle;

        // The Next button only shows after a win with a stage still to go.
        if (nextButton != null)
            nextButton.gameObject.SetActive(!fromMap && playerWon && hasNextStage);

        // The map button only shows after a map battle is won (and it wasn't the boss).
        if (mapButton != null)
            mapButton.gameObject.SetActive(fromMap && playerWon && !allCleared);
    }

    // Shows a button and changes the words on it (its child Text).
    void SetButton(Button button, string label)
    {
        if (button == null)
            return;

        button.gameObject.SetActive(true);

        // GetComponentInChildren finds the first Text inside the button.
        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
            text.text = label;
    }

    // Hides the panel.
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // Moves on to the next stage and loads the battle again. Battle System reads
    // the new stage number from StageMemory when the scene starts.
    void NextStage()
    {
        StageMemory.Advance();
        ReloadBattle();
    }

    // Goes back to the map after winning a map battle.
    void BackToMap()
    {
        // DEV ONLY: after a test battle this button goes to the developer options.
        if (TestBattleMemory.Active)
        {
            SceneManager.LoadScene(devOptionsSceneName);
            return;
        }

        RunMemory.FinishBattle();
        SceneManager.LoadScene(mapSceneName);
    }

    // Retry: starts the whole game over, exactly like stopping and pressing Play
    // again. All progress (map position, stage, artifacts, placed effects) is
    // forgotten, and the main menu opens (or the Restart Scene, if no menu).
    void Restart()
    {
        // DEV ONLY: after a test battle this button plays the same test again
        // (the run is NOT touched).
        if (TestBattleMemory.Active)
        {
            ReloadBattle();
            return;
        }

        RunMemory.Reset();
        StageMemory.Reset();
        SceneManager.LoadScene(string.IsNullOrEmpty(menuSceneName) ? restartSceneName : menuSceneName);
    }

    // Loads the current (battle) scene again. Everything (HP, decks, units) is
    // rebuilt from scratch; the stage memory is kept.
    void ReloadBattle()
    {
        Scene current = SceneManager.GetActiveScene();
        SceneManager.LoadScene(current.name);
    }
}