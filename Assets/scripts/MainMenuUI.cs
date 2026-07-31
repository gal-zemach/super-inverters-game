using UnityEngine;
using UnityEngine.UI;

namespace Game
{
	// Main menu: multiplayer and single-player both active.
	public class MainMenuUI : MonoBehaviour
	{
		private const string MultiplayerScene = "Multiplayer";
		private const string LevelMenuScene = "level_menu";

		[SerializeField] private Button singlePlayerButton;
		[SerializeField] private Button multiplayerButton;

		private SceneLoader sceneLoader;

		private void Awake()
		{
			sceneLoader = GetComponent<SceneLoader>();
			if (sceneLoader == null)
				sceneLoader = gameObject.AddComponent<SceneLoader>();

			if (singlePlayerButton == null)
				singlePlayerButton = transform.Find("singleplayer button")?.GetComponent<Button>();
			if (multiplayerButton == null)
				multiplayerButton = transform.Find("multiplayer button")?.GetComponent<Button>();

			// Every path home passes the main menu, so this is the reliable
			// reset point for an abandoned 1v1 level pick.
			Multiplayer.MultiplayerLevelSelection.Clear();

			WireButton(singlePlayerButton, OnSinglePlayerClicked);
			WireButton(multiplayerButton, OnMultiplayerClicked);
		}

		private void OnSinglePlayerClicked()
		{
			sceneLoader.LoadSceneByName(LevelMenuScene);
		}

		// 1v1: the host picks the level BEFORE hosting, so the button routes
		// through the level-select screen in pick mode. Guests arriving from a
		// shared ?room= link skip the pick — the level is the host's to choose,
		// and the lobby auto-joins from the URL.
		private void OnMultiplayerClicked()
		{
			if (!string.IsNullOrEmpty(
				    Multiplayer.MultiplayerBootstrap.ReadRoomFromUrl(Application.absoluteURL)))
			{
				sceneLoader.LoadSceneByName(MultiplayerScene);
				return;
			}

			Multiplayer.MultiplayerLevelSelection.BeginPick();
			sceneLoader.LoadSceneByName(LevelMenuScene);
		}

		private void WireButton(Button button, UnityEngine.Events.UnityAction onClick)
		{
			if (button == null) return;

			button.interactable = true;
			button.transition = Selectable.Transition.ColorTint;

			// Grey is the resting look for every button; the selected/hovered one
			// goes a darker tone so keyboard/gamepad focus stays visible.
			var colors = button.colors;
			colors.normalColor = new Color(0.68f, 0.68f, 0.68f, 1f);
			colors.highlightedColor = new Color(0.5f, 0.5f, 0.5f, 1f);
			colors.pressedColor = new Color(0.35f, 0.35f, 0.35f, 1f);
			colors.selectedColor = colors.highlightedColor;
			colors.disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.5f);
			colors.colorMultiplier = 1f;
			button.colors = colors;

			var image = button.GetComponent<Image>();
			if (image != null)
				image.color = Color.white;

			// Dark label: the button image is white in its normal state (the tint
			// only greys it when selected/pressed), so a near-white label is
			// invisible until the button is selected.
			var label = button.GetComponentInChildren<Text>();
			if (label != null)
				label.color = new Color(0.15f, 0.15f, 0.15f, 1f);

			button.onClick.RemoveAllListeners();
			button.onClick.AddListener(onClick);
		}
	}
}
