using System.Collections.Generic;
using General.MiniGames.Maze;
using UnityEngine;

namespace General.Bots
{
    public class BotMaze
    {
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        private readonly List<Vector2Int> _path = new();
        private readonly Queue<Vector2Int> _queue = new();
        private readonly Dictionary<Vector2Int, Vector2Int> _cameFrom = new();

        private int _pathIndex;
        private float _repathTime;
        private float _stuckTime;
        private Vector2 _lastPosition;


        public void Reset()
        {
            _path.Clear();
            _pathIndex = 0;
            _repathTime = 0f;
            _stuckTime = 0f;
            _lastPosition = Vector2.zero;
        }


        public void Tick(BotContext ctx)
        {
            MazeMediator maze = MazeMediator.Instance;

            if (maze == null || !maze.HasGrid)
            {
                ctx.DesiredVelocity = Vector2.zero;
                return;
            }

            float speed = ctx.Speed * ctx.Profile.Skill.MoveScale;
            Vector2 position = ctx.Position;

            if (!maze.TryWorldToCell(position, out Vector2Int cell))
            {
                ctx.DesiredVelocity = Vector2.zero;
                return;
            }

            if (!maze.IsCorridor(cell) && !TryNearestCorridor(maze, cell, out cell))
            {
                ctx.DesiredVelocity = Vector2.zero;
                return;
            }

            if (maze.TryCellCenter(maze.Center, out Vector2 finish)
                && (finish - position).sqrMagnitude < 0.64f
                && ctx.Profile.Skill.HoldFinish)
            {
                ctx.DesiredVelocity = Vector2.zero;
                _path.Clear();
                return;
            }

            _repathTime -= ctx.DeltaTime;

            if (_path.Count == 0 || _pathIndex >= _path.Count || _repathTime <= 0f)
            {
                Vector2Int goal = ChooseGoal(maze, cell, ctx.Profile.Skill);
                BuildPath(maze, cell, goal);
                _repathTime = _path.Count == 0 ? 0.25f : ctx.Profile.Skill.RepathInterval;
            }

            if (_pathIndex >= _path.Count || !maze.TryCellCenter(_path[_pathIndex], out Vector2 waypoint))
            {
                ctx.DesiredVelocity = Vector2.zero;
                return;
            }

            Vector2 toWaypoint = waypoint - position;

            if (toWaypoint.sqrMagnitude < 0.04f)
            {
                _pathIndex++;

                if (_pathIndex >= _path.Count || !maze.TryCellCenter(_path[_pathIndex], out waypoint))
                {
                    ctx.DesiredVelocity = Vector2.zero;
                    return;
                }

                toWaypoint = waypoint - position;
            }

            Vector2 move = BotSense.AvoidWalls(position, toWaypoint, 0.2f, 0.45f);
            ctx.DesiredVelocity = move * speed;

            float moved = (position - _lastPosition).sqrMagnitude;
            _lastPosition = position;
            _stuckTime = moved < 0.0004f ? _stuckTime + ctx.DeltaTime : 0f;

            if (_stuckTime < 0.4f)
                return;

            _stuckTime = 0f;
            _path.Clear();
            _repathTime = 0f;
            ctx.DesiredVelocity = Random.insideUnitCircle.normalized * speed * 0.5f;
        }


        private static Vector2Int ChooseGoal(MazeMediator maze, Vector2Int from, BotSkill skill)
        {
            if (Random.value < skill.WanderChance && TryRandomWalk(maze, from, out Vector2Int wander))
                return wander;

            return maze.Center;
        }


        private static bool TryRandomWalk(MazeMediator maze, Vector2Int from, out Vector2Int result)
        {
            result = from;
            int steps = Random.Range(4, 12);
            bool moved = false;

            for (int i = 0; i < steps; i++)
            {
                Vector2Int direction = Directions[Random.Range(0, Directions.Length)];
                Vector2Int next = result + direction;

                if (!maze.IsCorridor(next))
                    continue;

                result = next;
                moved = true;
            }

            return moved && result != from;
        }


        private static bool TryNearestCorridor(MazeMediator maze, Vector2Int cell, out Vector2Int found)
        {
            for (int radius = 1; radius <= 4; radius++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    for (int y = -radius; y <= radius; y++)
                    {
                        if (Mathf.Abs(x) != radius && Mathf.Abs(y) != radius)
                            continue;

                        Vector2Int candidate = cell + new Vector2Int(x, y);

                        if (!maze.IsCorridor(candidate))
                            continue;

                        found = candidate;
                        return true;
                    }
                }
            }

            found = cell;
            return false;
        }


        private void BuildPath(MazeMediator maze, Vector2Int from, Vector2Int goal)
        {
            _path.Clear();
            _pathIndex = 0;
            _cameFrom.Clear();
            _queue.Clear();

            if (!maze.IsCorridor(goal))
                goal = maze.Center;

            if (!maze.IsCorridor(from) || !maze.IsCorridor(goal) || from == goal)
                return;

            _queue.Enqueue(from);
            _cameFrom.Add(from, from);
            bool found = false;

            while (_queue.Count > 0)
            {
                Vector2Int current = _queue.Dequeue();

                if (current == goal)
                {
                    found = true;
                    break;
                }

                for (int i = 0; i < Directions.Length; i++)
                {
                    Vector2Int next = current + Directions[i];

                    if (_cameFrom.ContainsKey(next) || !maze.IsCorridor(next))
                        continue;

                    _cameFrom.Add(next, current);
                    _queue.Enqueue(next);
                }
            }

            if (!found)
                return;

            Vector2Int step = goal;

            while (step != from)
            {
                _path.Add(step);
                step = _cameFrom[step];
            }

            _path.Reverse();
        }
    }
}
