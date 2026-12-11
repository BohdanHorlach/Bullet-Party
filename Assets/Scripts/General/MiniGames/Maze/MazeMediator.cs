using Fusion;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace General.MiniGames.Maze
{
    public class MazeMediator : NetworkBehaviour
    {
        [SerializeField] private MazeFiller _mazeFiller;
        [SerializeField] private Tilemap _roadMap;
        [SerializeField] private Tilemap _wallMap;
        [SerializeField] private int _width = 51;
        [SerializeField] private int _height = 51;
        [SerializeField, Min(0)] private float _penaltyForCarve = 40f;

        [Networked, OnChangedRender(nameof(OnMazeSeedChanged))]
        private int MazeSeed { get; set; }

        private readonly MazeGenerator _mazeGenerator = new();
        private GridData _grid;

        public static MazeMediator Instance { get; private set; }
        public bool HasGrid => _grid.Grid != null;
        public Vector2Int Center => _grid.Center;


        public override void Spawned()
        {
            Instance = this;
            base.Spawned();

            if (HasStateAuthority)
                MazeSeed = PickSeed();
            else if (MazeSeed != 0)
                RegenerateAndFill();
        }


        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this)
                Instance = null;

            base.Despawned(runner, hasState);
        }


        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }


        public bool IsCorridor(Vector2Int cell)
        {
            if (!HasGrid)
                return false;

            if (cell.x < 0 || cell.y < 0 || cell.x >= _grid.Width || cell.y >= _grid.Height)
                return false;

            return _grid.Grid[cell.x, cell.y] == CellType.Corridor;
        }


        public bool TryWorldToCell(Vector2 world, out Vector2Int cell)
        {
            cell = default;

            if (!HasGrid || _roadMap == null)
                return false;

            Vector3Int tile = _roadMap.WorldToCell(world);
            cell = new Vector2Int(tile.x + _grid.Width / 2, tile.y + _grid.Height / 2);
            return cell.x >= 0 && cell.y >= 0 && cell.x < _grid.Width && cell.y < _grid.Height;
        }


        public bool TryCellCenter(Vector2Int cell, out Vector2 world)
        {
            world = default;

            if (!HasGrid || _roadMap == null)
                return false;

            if (cell.x < 0 || cell.y < 0 || cell.x >= _grid.Width || cell.y >= _grid.Height)
                return false;

            Vector3Int tile = new Vector3Int(cell.x - _grid.Width / 2, cell.y - _grid.Height / 2, 0);
            world = _roadMap.GetCellCenterWorld(tile);
            return true;
        }


        public void GenerateMaze()
        {
            if (!HasStateAuthority)
                return;

            MazeSeed = PickSeed();
        }


        private int PickSeed()
        {
            return unchecked((int)Runner.Tick * 486187739 + _width * 846463 + _height);
        }


        private void OnMazeSeedChanged()
        {
            if (MazeSeed == 0)
                return;

            RegenerateAndFill();
        }


        private void RegenerateAndFill()
        {
            GridData maze = _mazeGenerator.Generate(
                _width,
                _height,
                MazeSeed,
                _penaltyForCarve
            );

            _grid = maze;
            _mazeFiller.FillMap(maze, _roadMap, _wallMap);
        }
    }
}
