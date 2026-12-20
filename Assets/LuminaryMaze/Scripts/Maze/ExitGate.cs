using UnityEngine;

namespace LuminaryMaze
{
    public sealed class ExitGate : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if (!other.GetComponent<RunnerController>()) return;
            var game = GameManager.Instance;
            if (game == null || game.State != RunState.Playing) return;

            // The exit remains sealed until every gem in this maze has been collected.
            if (!game.ExitUnlocked) return;
            game.End(true);
        }
    }
}
