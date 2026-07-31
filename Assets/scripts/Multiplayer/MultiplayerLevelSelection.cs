using Photon.Pun;
using UnityEngine.SceneManagement;

namespace Multiplayer
{
	// S3 Phase A: carries the host's level pick from the level-select screen into
	// the Photon flow. The pick exists before any room does, so a static (not a
	// room property) is the carrier: main_menu 1v1 → BeginPick → level_menu →
	// HandleLevelPick stores the choice and loads the lobby, which auto-hosts.
	// Once in a room the choice travels via PhotonNetwork.LoadLevel's synced-scene
	// room property, so no second copy of the state exists anywhere.
	// Cleared on MainMenuUI.Awake (every path home passes it) and on
	// MultiplayerBootstrap.ReturnToMainMenu.
	public static class MultiplayerLevelSelection
	{
		/// <summary>level_menu is in "1v1 pick" mode (pre-room). Set by the main menu.</summary>
		public static bool PickingForMultiplayer { get; private set; }

		/// <summary>Level scene chosen by the (prospective) host, e.g. "level_3".</summary>
		public static string ChosenLevel { get; private set; }

		public static bool HasChosenLevel => !string.IsNullOrEmpty(ChosenLevel);

		public static void BeginPick() => PickingForMultiplayer = true;

		/// <summary>Guests' picks are meaningless (the master's scene wins) — cleared on join.</summary>
		public static void ClearChoice() => ChosenLevel = null;

		public static void Clear()
		{
			PickingForMultiplayer = false;
			ChosenLevel = null;
		}

		// Called by SceneLoader.LoadSceneByName for every by-name load. Returns
		// true when the click was consumed by the multiplayer flow.
		public static bool HandleLevelPick(string sceneName)
		{
			if (!IsLevelScene(sceneName)) return false;

			if (PhotonNetwork.InRoom)
			{
				// Mid-session re-pick (game-over "Change Level"): only the master
				// chooses. Guests are only on this screen because the synced-scene
				// property dragged them along — swallow their clicks.
				if (!PhotonNetwork.IsMasterClient) return true;
				ChosenLevel = sceneName;
				PhotonNetwork.LoadLevel(ResolveMultiplayerScene(sceneName));
				return true;
			}

			if (PickingForMultiplayer)
			{
				ChosenLevel = sceneName;
				PickingForMultiplayer = false;
				SceneManager.LoadScene(MultiplayerSceneNames.LobbySceneName);
				return true;
			}

			return false; // single-player: load the level normally
		}

		// Strict "level_1".."level_5" — "level_menu" and "level_1-multiplayer"
		// also start with "level_" and must NOT match.
		public static bool IsLevelScene(string sceneName)
		{
			return !string.IsNullOrEmpty(sceneName)
				&& sceneName.Length == 7
				&& sceneName.StartsWith("level_")
				&& sceneName[6] >= '1' && sceneName[6] <= '5';
		}

		// Until Phase B retrofits the SP scenes for multiplayer, only level_1 has
		// an MP-capable scene (the dedicated duplicate). Phase B collapses this
		// to identity.
		public static string ResolveMultiplayerScene(string levelName) =>
			levelName == "level_1" ? MultiplayerSceneNames.GameSceneName : levelName;
	}
}
