using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;

namespace Game {
	public class SceneLoader : MonoBehaviour {

		private const string MainMenuSceneName = "main_menu";

		public void LoadScene(int index) {
			// End-game Leave Level uses build index 1 — both peers exit together.
			if (index == 1)
			{
				var gameManager = GameObject.Find("Game")?.GetComponent<GameManager>();
				if (gameManager != null)
				{
					gameManager.RequestNetworkedExitToMainMenu();
					return;
				}

				SceneManager.LoadScene(MainMenuSceneName);
				return;
			}
			SceneManager.LoadScene(index);
		}

		public void ExitToMainMenu()
		{
			ExitToMainMenuLocal();
		}

		public void ExitToMainMenuLocal()
		{
			var gameManager = GameObject.Find("Game")?.GetComponent<GameManager>();
			if (gameManager != null)
			{
				gameManager.RequestLocalExitToMainMenu();
				return;
			}

			SceneManager.LoadScene(MainMenuSceneName);
		}

		public void LoadSceneByName(string sceneName) {
			// 1v1 flow: level clicks on the level-select screen are consumed by
			// the multiplayer pick (pre-room choice, or in-room master re-pick).
			if (Multiplayer.MultiplayerLevelSelection.HandleLevelPick(sceneName)) return;
			SceneManager.LoadScene(sceneName);
		}

		public void ReloadCurrentScene()
		{
			var gameManager = GameObject.Find("Game")?.GetComponent<GameManager>();
			if (gameManager != null)
			{
				gameManager.RequestNetworkedReplay();
				return;
			}

			int currentScene = SceneManager.GetActiveScene().buildIndex;
			LoadScene(currentScene);
		}

		public void LoadRandomScene() {
			// By name: the old build-index range predates the current scene order
			// and could land on menu scenes. In the 1v1 flow random pins to
			// level_1 until every level is multiplayer-capable (S3 Phase B).
			bool multiplayerPick = Multiplayer.MultiplayerLevelSelection.PickingForMultiplayer
				|| PhotonNetwork.InRoom;
			int levelNumber = multiplayerPick ? 1 : Random.Range(1, 6);
			LoadSceneByName("level_" + levelNumber);
		}
	}
}
