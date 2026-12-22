using System;
using System.Collections.Generic;

namespace ProjectHell
{
    internal sealed class ArenaLayout
    {
        private readonly bool[,] floor;
        private readonly bool[,] corridor;
        private readonly bool[,] islands;
        private readonly List<Room> rooms = new List<Room>();

        public int Width { get; }
        public int Height { get; }

        private ArenaLayout(int width, int height)
        {
            Width = width;
            Height = height;
            floor = new bool[Width, Height];
            corridor = new bool[Width, Height];
            islands = new bool[Width, Height];
        }

        public readonly struct Room
        {
            public readonly int X, Y, Width, Height, Column, Row;
            public int CenterX => X + Width / 2;
            public int CenterY => Y + Height / 2;

            public Room(int x, int y, int width, int height, int column, int row)
            {
                X = x;
                Y = y;
                Width = width;
                Height = height;
                Column = column;
                Row = row;
            }
        }

        public IReadOnlyList<Room> Rooms => rooms;
        public bool IsFloor(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height && floor[x, y];
        public bool IsCorridor(int x, int y) => corridor[x, y];
        public bool IsIsland(int x, int y) => islands[x, y];

        public static ArenaLayout TestingGround()
        {
            var layout = new ArenaLayout(41, 29);
            layout.AddRoom(new Room(1, 1, 39, 27, 1, 1));
            return layout;
        }

        public static ArenaLayout Hub()
        {
            var layout = new ArenaLayout(23, 15);
            layout.AddRoom(new Room(1, 1, 21, 13, 1, 1));
            return layout;
        }

        public static ArenaLayout HeavenShop()
        {
            var layout = new ArenaLayout(17, 13);
            layout.AddRoom(new Room(1, 1, 15, 11, 1, 1));
            return layout;
        }

        public static ArenaLayout Generate(int seed, int islandCount, int roomWidth = 13, int roomHeight = 9)
        {
            roomWidth = Math.Max(13, roomWidth);
            roomHeight = Math.Max(9, roomHeight);
            var random = new Random(seed);
            var layout = new ArenaLayout(3 * roomWidth + 2, 3 * roomHeight + 2);
            int startWidth = roomWidth - 2;
            int startHeight = roomHeight - 2;
            layout.AddRoom(new Room(layout.Width / 2 - startWidth / 2, layout.Height / 2 - startHeight / 2,
                startWidth, startHeight, 1, 1));

            for (int row = 0; row < 3; row++)
                for (int column = 0; column < 3; column++)
                {
                    if (row == 1 && column == 1)
                        continue;
                    if (row != 1 && column != 1 && random.Next(4) == 0)
                        continue;

                    int width = random.Next(roomWidth - 5, roomWidth - 1);
                    int height = random.Next(roomHeight - 3, roomHeight);
                    int x = 1 + column * roomWidth + random.Next(roomWidth - width);
                    int y = 1 + row * roomHeight + random.Next(roomHeight - height);
                    layout.AddRoom(new Room(x, y, width, height, column, row));
                }

            var connected = new HashSet<int> { 0 };
            var links = new List<(int from, int to)>();
            while (connected.Count < layout.rooms.Count)
            {
                links.Clear();
                for (int from = 0; from < layout.rooms.Count; from++)
                    for (int to = 0; to < layout.rooms.Count; to++)
                        if (connected.Contains(from) && !connected.Contains(to) &&
                            AreNeighbors(layout.rooms[from], layout.rooms[to]))
                            links.Add((from, to));

                var link = links[random.Next(links.Count)];
                layout.Connect(layout.rooms[link.from], layout.rooms[link.to], random);
                connected.Add(link.to);
            }

            for (int from = 0; from < layout.rooms.Count; from++)
                for (int to = from + 1; to < layout.rooms.Count; to++)
                    if (AreNeighbors(layout.rooms[from], layout.rooms[to]) && random.Next(5) == 0)
                        layout.Connect(layout.rooms[from], layout.rooms[to], random);

            for (int attempt = 0; attempt < 100 && islandCount > 0; attempt++)
            {
                Room room = layout.rooms[random.Next(1, layout.rooms.Count)];
                int x = random.Next(room.X + 1, room.X + room.Width - 2);
                int y = random.Next(room.Y + 1, room.Y + room.Height - 1);
                if (layout.TryPlaceIsland(x, y))
                    islandCount--;
            }
            return layout;
        }

        private void AddRoom(Room room)
        {
            rooms.Add(room);
            for (int x = room.X; x < room.X + room.Width; x++)
                for (int y = room.Y; y < room.Y + room.Height; y++)
                    floor[x, y] = true;
        }

        private static bool AreNeighbors(Room a, Room b) =>
            Math.Abs(a.Column - b.Column) + Math.Abs(a.Row - b.Row) == 1;

        private void Connect(Room a, Room b, Random random)
        {
            int x = a.CenterX;
            int y = a.CenterY;
            int bendX = (x + b.CenterX) / 2 + random.Next(-1, 2);
            int bendY = (y + b.CenterY) / 2 + random.Next(-1, 2);
            if (a.Row == b.Row)
            {
                CarveLine(ref x, ref y, bendX, y);
                CarveLine(ref x, ref y, x, b.CenterY);
            }
            else
            {
                CarveLine(ref x, ref y, x, bendY);
                CarveLine(ref x, ref y, b.CenterX, y);
            }
            CarveLine(ref x, ref y, b.CenterX, b.CenterY);
        }

        private void CarveLine(ref int x, ref int y, int endX, int endY)
        {
            while (true)
            {
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        floor[x + dx, y + dy] = true;
                        corridor[x + dx, y + dy] = true;
                    }

                if (x == endX && y == endY)
                    return;

                x += Math.Sign(endX - x);
                y += Math.Sign(endY - y);
            }
        }

        private bool TryPlaceIsland(int x, int y)
        {
            // A ring of floor around the island preserves routes on all sides.
            for (int ix = x - 1; ix <= x + 2; ix++)
                for (int iy = y - 1; iy <= y + 1; iy++)
                    if (!IsFloor(ix, iy) || IsCorridor(ix, iy))
                        return false;

            for (int ix = x; ix <= x + 1; ix++)
            {
                floor[ix, y] = false;
                islands[ix, y] = true;
            }
            return true;
        }
    }
}
