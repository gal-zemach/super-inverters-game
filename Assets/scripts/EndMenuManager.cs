using System;
using System.Collections;
using System.Collections.Generic;
using Game;
using Photon.Pun;
using UnityEngine;
using UnityEngine.UI;
using Utils;

public class EndMenuManager : MonoBehaviour
{

	public Button[] buttons;
	private int selectedButtonIndex;

	private GameManager gameManager;
	private Animator titleAnimator;
	private float ANALOG_MOVE_THRESHOLD = 0.3f;
	private bool canInteract = true;

	void Awake()
	{
		gameManager = GameObject.Find("Game").GetComponent<GameManager>();
		
		Transform panel = transform.Find("Panel");
		Transform title = panel != null ? panel.Find("Title") : null;
		if (title != null)
			titleAnimator = title.GetComponent<Animator>();

		AddChangeLevelButton(panel);
		ApplyDesignedGameOverArt(panel);

		selectedButtonIndex = 0;
	}

	// S3: game-over "Change Level" → back to the level-select screen, built at
	// runtime by cloning the leave button so none of the six scenes that
	// instance EndGameMenu need editing.
	private void AddChangeLevelButton(Transform panel)
	{
		// The in-game pause menu reuses this component (and its legacy panel
		// still contains a deactivated "LeaveLevel button") — the extra button
		// belongs on the real game-over menu only.
		if (gameObject.name != Values.END_GAME_MENU_GAMEOBJ_NAME) return;
		if (panel == null) return;

		// In multiplayer only the master picks the next level; the guest is
		// dragged along by the synced-scene property.
		if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient) return;

		Button leaveButton = null;
		Button replayButton = null;
		foreach (var candidate in panel.GetComponentsInChildren<Button>(true))
		{
			if (candidate.name.Contains("Leave") || candidate.name.Contains("MainMenu")
			    || candidate.name.Contains("Back"))
				leaveButton = candidate;
			else if (candidate.name.Contains("Replay"))
				replayButton = candidate;
		}
		if (leaveButton == null)
		{
			Debug.LogWarning("EndMenuManager: no leave button found to clone for Change Level.");
			return;
		}

		var cloneGo = Instantiate(leaveButton.gameObject, leaveButton.transform.parent);
		cloneGo.name = "ChangeLevel button"; // must dodge ApplyDesignedGameOverArt's name filter

		// The clone inherits the leave button's word-art child AND its
		// persistent SceneLoader.LoadScene(1) onClick (persistent calls can't
		// be removed at runtime — replace the whole event). Strip both.
		var changeButton = cloneGo.GetComponent<Button>();
		changeButton.onClick = new Button.ButtonClickedEvent();
		changeButton.onClick.AddListener(() => gameManager.RequestChangeLevel());
		foreach (Transform child in cloneGo.transform)
			Destroy(child.gameObject);
		AddLabel(cloneGo.transform, "CHANGE LEVEL");

		// Three rows now share the space two used to: nudge positions and drop
		// the uniform scale a notch so the rows don't overlap.
		SetButtonRow(replayButton, -100f);
		SetButtonRow(changeButton, -185f);
		SetButtonRow(leaveButton, -270f);

		// Gamepad nav: slot between replay and leave.
		if (buttons != null && buttons.Length > 0)
		{
			var list = new List<Button>(buttons);
			list.Insert(Mathf.Min(1, list.Count), changeButton);
			buttons = list.ToArray();
		}
	}

	private static void SetButtonRow(Button button, float y)
	{
		if (button == null) return;
		var rect = (RectTransform)button.transform;
		rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
		rect.localScale = new Vector3(2f, 2f, 2f);
	}

	private static void AddLabel(Transform buttonRoot, string content)
	{
		var go = new GameObject("Text", typeof(RectTransform));
		go.transform.SetParent(buttonRoot, false);
		var rect = (RectTransform)go.transform;
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		var text = go.AddComponent<Text>();
		text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		text.fontSize = 20; // parent scale 2 → reads like the sibling word art
		text.fontStyle = FontStyle.Bold;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = new Color(0.15f, 0.15f, 0.15f, 1f);
		text.text = content;
	}

	private static void ApplyDesignedGameOverArt(Transform panel)
	{
		if (panel == null) return;

		var exitArt = UiArt.GameOverExit;
		if (exitArt == null) return;

		foreach (var button in panel.GetComponentsInChildren<Button>(true))
		{
			// The pause menu shares this component for controller nav, and its
			// runtime-built buttons (under "MenuButtons") must keep the uniform
			// placeholder look — the name filter below would hijack "Back to
			// Main Menu" into game-over word art.
			if (button.transform.parent != null && button.transform.parent.name == "MenuButtons") continue;
			if (!button.name.Contains("MainMenu") && !button.name.Contains("Back")) continue;
			var image = button.GetComponent<Image>();
			if (image == null) continue;
			image.sprite = exitArt;
			image.type = Image.Type.Simple;
			image.color = Color.white;
			image.preserveAspect = true;
			var label = button.GetComponentInChildren<Text>();
			if (label != null) label.text = string.Empty;
		}
	}

	// Use this for initialization
	void Start () {
		
	}
	
	// Update is called once per frame
	void Update ()
	{
		CheckAxis("J1_PS4_LeftStick_Vertical");
		CheckAxis("J2_PS4_LeftStick_Vertical");

		CheckButton("J1_XBOX_X");
		CheckButton("J2_XBOX_X");
	}

	private void CheckAxis(String axis)
	{
		if (!canInteract)
			return;
		
		var axisValue = Input.GetAxis(axis);
		if (Mathf.Abs(axisValue) > ANALOG_MOVE_THRESHOLD)
		{
			canInteract = false;
			StartCoroutine(MenuChange(axisValue));
		}
	}
	
	private void CheckButton(String button)
	{
		if (Input.GetButtonDown(button))
		{
			buttons[selectedButtonIndex].onClick.Invoke();
			if (GameManager.LocalPauseActive)
			{
				gameManager.RestartMusic();
				gameManager.TogglePauseMenu();
			}
		}
	}

	IEnumerator MenuChange(float axisValue)
	{		
		selectedButtonIndex = Mod(selectedButtonIndex + (int) Mathf.Sign(axisValue), buttons.Length);
		buttons[selectedButtonIndex].Select();  
		
		yield return new WaitForSecondsRealtime(0.1f);
		canInteract = true;   // After the wait is over, the player can interact with the menu again.
	}

	public void setAnimation(int playerId) {
		if (titleAnimator == null)
			return;

		// Game over freezes Time.timeScale (grenades must hang mid-air, like pause);
		// the win word-art still has to animate, so run this animator on unscaled time.
		titleAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
		titleAnimator.SetInteger("winId", playerId);
	}

	int Mod(int x, int m) 
	{
		int r = x % m;
		return r < 0 ? r + m : r;
	}
}
