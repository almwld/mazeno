using UnityEngine;

namespace LuminaryMaze
{
    public sealed class MinimapFollow : MonoBehaviour
    {
        public MazeGenerator maze;
        public float height = 48f;
        public float followSharpness = 12f;

        void LateUpdate()
        {
            if (maze == null) return;
            Vector3 center = maze.transform.position +
                new Vector3(maze.width * maze.cellSize * .5f, height, maze.height * maze.cellSize * .5f);
            transform.position = Vector3.Lerp(transform.position, center, followSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }
}
