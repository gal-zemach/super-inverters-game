using Photon.Pun;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
	// Level-select screen: "BOT DIFFICULTY ◀ 4 ▶" stepper, bottom-center.
	// The row is built at runtime onto the scene canvas (same approach as the
	// pause menu's runtime buttons) so the scene only needs this component.
	// Up/Down arrows, W/S or a gamepad stick step the tier; the ◀ ▶ buttons
	// are mouse-clickable. Level navigation on this screen is horizontal, so
	// the vertical axis is free. The choice persists via BotDifficulty.
	//
	// S3: this screen doubles as the 1v1 level picker. Bot difficulty is a
	// single-player concept, so in the 1v1 flows the stepper is replaced by a
	// mode hint (and, pre-room, a join-with-a-code escape hatch so a guest who
	// only has a room code isn't forced through a meaningless level pick).
	public class BotDifficultyUI : MonoBehaviour
	{
		private const float AxisThreshold = 0.3f;

		private Text _valueText;
		private bool _axisReady = true;

		private void Start()
		{
			var canvas = FindObjectOfType<Canvas>();
			if (canvas == null) return;

			if (PhotonNetwork.InRoom)
			{
				// Mid-session re-pick: the master chooses; the guest was dragged
				// here by the synced-scene property and their clicks are inert.
				BuildHint(canvas.transform, PhotonNetwork.IsMasterClient
					? "1v1 — PICK THE NEXT LEVEL"
					: "HOST IS PICKING THE LEVEL...");
				return;
			}

			if (Multiplayer.MultiplayerLevelSelection.PickingForMultiplayer)
			{
				BuildHint(canvas.transform, "1v1 — PICK A LEVEL TO HOST");
				BuildJoinInsteadButton(canvas.transform);
				return;
			}

			BuildRow(canvas.transform);
			RefreshValue();
		}

		private void Update()
		{
			// The stepper only exists in single-player mode (see Start).
			if (_valueText == null) return;

			if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
				Step(+1);
			else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
				Step(-1);

			CheckAxis("J1_PS4_LeftStick_Vertical");
			CheckAxis("J2_PS4_LeftStick_Vertical");
		}

		// Gamepad: one step per stick flick (re-arms when the stick returns to
		// neutral). Stick up is negative on this project's PS4 vertical mapping
		// (same convention EndMenuManager navigates by).
		private void CheckAxis(string axis)
		{
			float v = Input.GetAxis(axis);
			if (Mathf.Abs(v) < AxisThreshold)
			{
				_axisReady = true;
				return;
			}
			if (!_axisReady) return;
			_axisReady = false;
			Step(v < 0 ? +1 : -1);
		}

		private void Step(int delta)
		{
			BotDifficulty.Tier += delta;
			RefreshValue();
		}

		private void RefreshValue()
		{
			if (_valueText != null)
				_valueText.text = BotDifficulty.Tier + " / " + BotDifficulty.MaxTier;
		}

		// ---- runtime UI construction --------------------------------------

		private void BuildHint(Transform canvas, string message)
		{
			var row = CreateRect("MultiplayerPickHint", canvas);
			row.anchorMin = new Vector2(0.5f, 0f);
			row.anchorMax = new Vector2(0.5f, 0f);
			row.pivot = new Vector2(0.5f, 0f);
			row.anchoredPosition = new Vector2(0f, 28f);
			row.sizeDelta = new Vector2(720f, 44f);
			MakeText(row, "Hint", message, 26, FontStyle.Bold,
				Vector2.zero, new Vector2(720f, 44f));
		}

		// A guest holding a room code shouldn't have to pick a level first:
		// this drops the pick and goes straight to the lobby's join field
		// (no chosen level → the lobby does NOT auto-host).
		private void BuildJoinInsteadButton(Transform canvas)
		{
			var row = CreateRect("JoinWithCodeRow", canvas);
			row.anchorMin = new Vector2(0.5f, 0f);
			row.anchorMax = new Vector2(0.5f, 0f);
			row.pivot = new Vector2(0.5f, 0f);
			row.anchoredPosition = new Vector2(0f, 76f);
			row.sizeDelta = new Vector2(720f, 40f);
			var text = MakeText(row, "JoinWithCode", "HAVE A ROOM CODE? JOIN A GAME ▶", 22,
				FontStyle.Normal, Vector2.zero, new Vector2(720f, 40f));
			AddTextButton(text, () =>
			{
				Multiplayer.MultiplayerLevelSelection.Clear();
				UnityEngine.SceneManagement.SceneManager.LoadScene(
					Multiplayer.MultiplayerSceneNames.LobbySceneName);
			});
		}

		private void BuildRow(Transform canvas)
		{
			var row = CreateRect("BotDifficultyRow", canvas);
			row.anchorMin = new Vector2(0.5f, 0f);
			row.anchorMax = new Vector2(0.5f, 0f);
			row.pivot = new Vector2(0.5f, 0f);
			row.anchoredPosition = new Vector2(0f, 28f);
			row.sizeDelta = new Vector2(560f, 44f);

			MakeText(row, "Label", "BOT DIFFICULTY", 24, FontStyle.Normal,
				new Vector2(-90f, 0f), new Vector2(280f, 44f));

			var left = MakeText(row, "StepDown", "◀", 26, FontStyle.Bold,
				new Vector2(90f, 0f), new Vector2(40f, 44f));
			AddTextButton(left, () => Step(-1));

			_valueText = MakeText(row, "Value", "", 26, FontStyle.Bold,
				new Vector2(160f, 0f), new Vector2(100f, 44f));

			var right = MakeText(row, "StepUp", "▶", 26, FontStyle.Bold,
				new Vector2(230f, 0f), new Vector2(40f, 44f));
			AddTextButton(right, () => Step(+1));
		}

		private static RectTransform CreateRect(string name, Transform parent)
		{
			var go = new GameObject(name, typeof(RectTransform));
			go.transform.SetParent(parent, false);
			return (RectTransform)go.transform;
		}

		private static Text MakeText(RectTransform parent, string name, string content,
			int size, FontStyle style, Vector2 pos, Vector2 sizeDelta)
		{
			var rect = CreateRect(name, parent);
			rect.anchoredPosition = pos;
			rect.sizeDelta = sizeDelta;
			var text = rect.gameObject.AddComponent<Text>();
			text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			text.fontSize = size;
			text.fontStyle = style;
			text.alignment = TextAnchor.MiddleCenter;
			text.color = new Color(0.9f, 0.9f, 0.9f, 1f);
			text.text = content;
			return text;
		}

		// A Button whose target graphic is the text itself: no sprites needed
		// (this project's UI avoids the builtin UISprite, which errors here),
		// and automatic navigation is off so arrow keys can't steal selection
		// from the level buttons.
		private static void AddTextButton(Text text, UnityEngine.Events.UnityAction onClick)
		{
			var button = text.gameObject.AddComponent<Button>();
			button.targetGraphic = text;
			var nav = button.navigation;
			nav.mode = Navigation.Mode.None;
			button.navigation = nav;
			var colors = button.colors;
			colors.highlightedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
			colors.pressedColor = new Color(0.4f, 0.4f, 0.4f, 1f);
			button.colors = colors;
			button.onClick.AddListener(onClick);
		}
	}
}
