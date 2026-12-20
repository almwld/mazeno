using UnityEngine;
using System.Collections.Generic;

namespace LuminaryMaze
{
    public sealed class GuardianChase : MonoBehaviour
    {
        public Transform player;
        public MazeGenerator maze;
        public float detectRange = 5f;
        public float speed = 3.4f;
        public float repathSeconds = .35f;
        public float catchDistance = 1.15f;
        [Range(.25f, 2f)] public float interceptLookAheadCells = 1f;
        [Min(0f)] public float pursuitMemorySeconds = 2.8f;
        public Light hornGlow;
        public AudioSource warning;

        float repath;
        RunnerController runner;
        float warningBaseVolume;
        float hornBaseIntensity;
        float pursuitMemory;
        float investigationTimer;
        Vector2Int searchTarget;
        Vector2Int previousSearchCell;
        bool hasSearchTarget;
        bool hasPreviousSearchCell;
        float attackWindup;
        float attackCooldown;
        Transform visualRoot;
        Vector3 visualBaseScale;
        float visualPhase;
        Vector2Int lastKnownCell;
        bool hasLastKnownCell;
        readonly Queue<Vector2Int> path = new Queue<Vector2Int>();
        readonly Queue<Vector2Int> searchQueue = new Queue<Vector2Int>();
        readonly Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>(256);
        readonly List<Vector2Int> reversePath = new List<Vector2Int>(128);
        static readonly Vector2Int[] CardinalDirections =
            { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        public bool IsChasing { get; private set; }
        public bool IsSearching { get; private set; }
        public bool IsAttacking { get; private set; }
        public float AttackProgress => IsAttacking ? 1f - Mathf.Clamp01(attackWindup / .62f) : 0f;

        void Start()
        {
            // Each cleared stage increases pressure without changing the first-stage baseline.
            int clearedStages = Mathf.Clamp(GameManager.Instance != null ? GameManager.Instance.Stage - 1 : 0, 0, 12);
            speed *= 1f + clearedStages * .04f;
            detectRange += clearedStages * .15f;
            repathSeconds = Mathf.Max(.18f, repathSeconds - clearedStages * .01f);
        }

        void Awake()
        {
            if (player) runner = player.GetComponent<RunnerController>();
            if (warning) warningBaseVolume = warning.volume;
            if (hornGlow) hornBaseIntensity = hornGlow.intensity;
            var renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var item in renderers)
                if (item && item.transform != transform) { visualRoot = item.transform; break; }
            if (visualRoot) visualBaseScale = visualRoot.localScale;
        }

        void Update()
        {
            if (!player || !maze || GameManager.Instance == null ||
                GameManager.Instance.State != RunState.Playing)
            {
                IsChasing = false;
                IsSearching = false;
                IsAttacking = false;
                attackWindup = 0f;
                SetAlert(false);
                return;
            }

            if (runner == null) runner = player.GetComponent<RunnerController>();
            AnimatePresence();
            attackCooldown = Mathf.Max(0f, attackCooldown - Time.deltaTime);
            float distance = Vector3.Distance(transform.position, player.position);
            bool detected = distance <= detectRange && HasLineOfSight(WorldCell(transform.position), WorldCell(player.position));
            if (detected)
            {
                lastKnownCell = WorldCell(player.position);
                hasLastKnownCell = true;
                pursuitMemory = pursuitMemorySeconds;
                investigationTimer = 3.2f;
                hasSearchTarget = false;
            }
            else
            {
                pursuitMemory = Mathf.Max(0f, pursuitMemory - Time.deltaTime);
                if (pursuitMemory <= 0f) investigationTimer = Mathf.Max(0f, investigationTimer - Time.deltaTime);
            }

            bool searching = !detected && hasLastKnownCell && pursuitMemory <= 0f && investigationTimer > 0f;
            if (searching && (!hasSearchTarget || (path.Count == 0 && WorldCell(transform.position) == searchTarget)))
                hasSearchTarget = ChooseSearchTarget();
            bool chasing = detected || (hasLastKnownCell && (pursuitMemory > 0f || searching));
            IsChasing = chasing;
            IsSearching = searching;
            SetAlert(chasing);
            if (chasing)
            {
                float threat = detected
                    ? 1f - Mathf.Clamp01(distance / Mathf.Max(.1f, detectRange))
                    : searching ? .12f : .18f + .22f * (pursuitMemory / Mathf.Max(.1f, pursuitMemorySeconds));
                if (warning)
                {
                    warning.volume = warningBaseVolume * Mathf.Lerp(.55f, 1.6f, threat);
                    warning.pitch = Mathf.Lerp(.9f, 1.25f, threat);
                }
                if (hornGlow) hornGlow.intensity = hornBaseIntensity * Mathf.Lerp(.7f, 1.6f, threat);
            }
            if (!chasing)
            {
                path.Clear();
                return;
            }

            repath -= Time.deltaTime;
            if (repath <= 0f)
            {
                Vector2Int goal = detected ? InterceptCell() : pursuitMemory > 0f ? lastKnownCell : searchTarget;
                BuildPath(WorldCell(transform.position), goal);
                repath = repathSeconds;
            }

            // Follow corridor cell centers, then close the final distance inside the player's cell.
            if (path.Count > 0)
            {
                Vector3 waypoint = maze.CellWorld(path.Peek());
                waypoint.y = transform.position.y;
                Vector3 direction = waypoint - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude <= .1225f)
                {
                    path.Dequeue();
                }
                else
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(direction), 8f * Time.deltaTime);
                    transform.position = Vector3.MoveTowards(transform.position, waypoint,
                        speed * Time.deltaTime);
                }
            }
            else if (detected)
            {
                Vector3 target = player.position;
                target.y = transform.position.y;
                Vector3 direction = target - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > .1225f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(direction), 8f * Time.deltaTime);
                    transform.position = Vector3.MoveTowards(transform.position, target,
                        speed * Time.deltaTime);
                }
            }

            // Telegraph the strike so the player has a readable, fair dodge window.
            bool inStrikeRange = detected && distance < catchDistance;
            if (!inStrikeRange)
            {
                attackWindup = 0f;
                IsAttacking = false;
            }
            else if (runner != null && runner.IsDodging)
            {
                attackWindup = 0f;
                IsAttacking = false;
                attackCooldown = Mathf.Max(attackCooldown, .35f);
            }
            else if (attackCooldown <= 0f)
            {
                if (!IsAttacking) attackWindup = .62f;
                IsAttacking = true;
                attackWindup = Mathf.Max(0f, attackWindup - Time.deltaTime);
                if (hornGlow) hornGlow.intensity = hornBaseIntensity * Mathf.Lerp(1.8f, 3f, AttackProgress);
                if (warning) warning.pitch = Mathf.Lerp(1.18f, 1.42f, AttackProgress);
                if (attackWindup <= 0f)
                {
                    IsAttacking = false;
                    attackCooldown = 1.15f;
                    GameManager.Instance.End(false);
                }
            }
        }

        void AnimatePresence()
        {
            if (!visualRoot) return;
            visualPhase += Time.deltaTime * (path.Count > 0 ? 5.5f : 2.2f);
            float pulse = 1f + Mathf.Sin(visualPhase) * .035f;
            float stride = path.Count > 0 ? Mathf.Abs(Mathf.Sin(visualPhase * 1.7f)) * .045f : 0f;
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale,
                new Vector3(visualBaseScale.x * pulse, visualBaseScale.y * (pulse + stride), visualBaseScale.z * pulse),
                Time.deltaTime * 7f);
        }

        void SetAlert(bool active)
        {
            if (hornGlow)
            {
                hornGlow.enabled = active;
                if (!active) hornGlow.intensity = hornBaseIntensity;
            }
            if (!warning) return;
            if (!active)
            {
                warning.volume = warningBaseVolume;
                warning.pitch = 1f;
            }
            if (active && !warning.isPlaying) warning.Play();
            else if (!active && warning.isPlaying) warning.Stop();
        }

        Vector2Int WorldCell(Vector3 position)
        {
            return new Vector2Int(
                Mathf.Clamp(Mathf.FloorToInt((position.x - maze.transform.position.x) / maze.cellSize), 0, maze.width - 1),
                Mathf.Clamp(Mathf.FloorToInt((position.z - maze.transform.position.z) / maze.cellSize), 0, maze.height - 1));
        }

        bool HasLineOfSight(Vector2Int from, Vector2Int to)
        {
            int x = from.x;
            int y = from.y;
            int dx = Mathf.Abs(to.x - from.x);
            int dy = Mathf.Abs(to.y - from.y);
            int stepX = from.x < to.x ? 1 : -1;
            int stepY = from.y < to.y ? 1 : -1;
            int error = dx - dy;

            while (x != to.x || y != to.y)
            {
                int doubledError = error * 2;
                int nextX = x;
                int nextY = y;
                if (doubledError > -dy) { error -= dy; nextX += stepX; }
                if (doubledError < dx) { error += dx; nextY += stepY; }

                Vector2Int current = new Vector2Int(x, y);
                Vector2Int next = new Vector2Int(nextX, nextY);
                if (nextX != x && nextY != y)
                {
                    Vector2Int horizontal = new Vector2Int(nextX, y);
                    Vector2Int vertical = new Vector2Int(x, nextY);
                    bool horizontalRoute = maze.CanMove(current, horizontal) && maze.CanMove(horizontal, next);
                    bool verticalRoute = maze.CanMove(current, vertical) && maze.CanMove(vertical, next);
                    if (!horizontalRoute && !verticalRoute) return false;
                }
                else if (!maze.CanMove(current, next))
                {
                    return false;
                }

                x = nextX;
                y = nextY;
            }
            return true;
        }

        Vector2Int InterceptCell()
        {
            Vector2Int current = WorldCell(player.position);
            if (runner == null || runner.MotionAmount < .18f) return current;

            Vector3 heading = runner.CurrentHeading;
            Vector2Int step = Mathf.Abs(heading.x) >= Mathf.Abs(heading.z)
                ? (heading.x >= 0f ? Vector2Int.right : Vector2Int.left)
                : (heading.z >= 0f ? Vector2Int.up : Vector2Int.down);
            Vector2Int predicted = current;
            int lookAhead = Mathf.Max(1, Mathf.RoundToInt(interceptLookAheadCells));
            for (int i = 0; i < lookAhead; i++)
            {
                Vector2Int next = predicted + step;
                if (!maze.InBounds(next) || !maze.CanMove(predicted, next)) break;
                predicted = next;
            }
            return predicted;
        }

        bool ChooseSearchTarget()
        {
            Vector2Int origin = WorldCell(transform.position);
            int offset = Random.Range(0, CardinalDirections.Length);
            Vector2Int fallback = origin;
            bool foundFallback = false;
            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int candidate = origin + CardinalDirections[(offset + i) % CardinalDirections.Length];
                if (!maze.InBounds(candidate) || !maze.CanMove(origin, candidate)) continue;
                if (!foundFallback)
                {
                    fallback = candidate;
                    foundFallback = true;
                }
                if (hasPreviousSearchCell && candidate == previousSearchCell) continue;

                previousSearchCell = origin;
                hasPreviousSearchCell = true;
                searchTarget = candidate;
                return true;
            }

            previousSearchCell = origin;
            hasPreviousSearchCell = false;
            searchTarget = foundFallback ? fallback : origin;
            return true;
        }

        void BuildPath(Vector2Int start, Vector2Int goal)
        {
            path.Clear();
            searchQueue.Clear();
            cameFrom.Clear();
            reversePath.Clear();
            searchQueue.Enqueue(start);
            cameFrom[start] = start;
            while (searchQueue.Count > 0)
            {
                var cell = searchQueue.Dequeue();
                if (cell == goal) break;
                foreach (var direction in CardinalDirections)
                {
                    var next = cell + direction;
                    if (maze.CanMove(cell, next) && !cameFrom.ContainsKey(next))
                    {
                        cameFrom[next] = cell;
                        searchQueue.Enqueue(next);
                    }
                }
            }
            if (!cameFrom.ContainsKey(goal)) return;
            var current = goal;
            while (current != start)
            {
                reversePath.Add(current);
                current = cameFrom[current];
            }
            for (int i = reversePath.Count - 1; i >= 0; i--) path.Enqueue(reversePath[i]);
        }
    }
}
