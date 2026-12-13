using System;
using System.Collections.Generic;

namespace WackyTown.Town
{
    // util.js's SpatialHash: items that stay put, such as the town's solids, each filed under every cell its box covers. A query walks
    // the cells its box covers, by x and then by z, and gives each item once, in insertion order within a cell. The order matters:
    // the collisions push cars in the order the items come.
    public sealed class SpatialHash<T> where T : class
    {
        readonly double cell;
        readonly Dictionary<int, List<T>> map = new Dictionary<int, List<T>>();

        public SpatialHash(double cellSize)
        {
            cell = cellSize;
        }

        // util.js's _key: the two cell indices packed into one number, as the JavaScript does with shifts
        static int Key(int ix, int iz)
        {
            return ((ix + 2048) << 12) | (iz + 2048);
        }

        public void Insert(T item, double minX, double minZ, double maxX, double maxZ)
        {
            int x0 = (int)Math.Floor(minX / cell), x1 = (int)Math.Floor(maxX / cell);
            int z0 = (int)Math.Floor(minZ / cell), z1 = (int)Math.Floor(maxZ / cell);
            for (int ix = x0; ix <= x1; ix++)
            {
                for (int iz = z0; iz <= z1; iz++)
                {
                    int k = Key(ix, iz);
                    List<T> bucket;
                    if (!map.TryGetValue(k, out bucket))
                    {
                        bucket = new List<T>();
                        map[k] = bucket;
                    }
                    bucket.Add(item);
                }
            }
        }

        // The items in the cells the box covers, each once, added to found in the query's order.
        public void Query(double minX, double minZ, double maxX, double maxZ, List<T> found)
        {
            int x0 = (int)Math.Floor(minX / cell), x1 = (int)Math.Floor(maxX / cell);
            int z0 = (int)Math.Floor(minZ / cell), z1 = (int)Math.Floor(maxZ / cell);
            var seen = new HashSet<T>();
            for (int ix = x0; ix <= x1; ix++)
            {
                for (int iz = z0; iz <= z1; iz++)
                {
                    List<T> bucket;
                    if (!map.TryGetValue(Key(ix, iz), out bucket)) continue;
                    foreach (T item in bucket)
                    {
                        if (seen.Add(item)) found.Add(item);
                    }
                }
            }
        }
    }

    // util.js's DynamicGrid: a loose grid for things that move. It is cleared and filled again every frame, and a query takes the
    // cells a square of half-width r about a point covers, each item once.
    public sealed class DynamicGrid<T> where T : class
    {
        readonly double cell;
        readonly Dictionary<int, List<T>> map = new Dictionary<int, List<T>>();

        public DynamicGrid(double cellSize)
        {
            cell = cellSize;
        }

        static int Key(int ix, int iz)
        {
            return ((ix + 2048) << 12) | (iz + 2048);
        }

        public void Clear()
        {
            map.Clear();
        }

        public void Add(T item, double x, double z)
        {
            int k = Key((int)Math.Floor(x / cell), (int)Math.Floor(z / cell));
            List<T> bucket;
            if (!map.TryGetValue(k, out bucket))
            {
                bucket = new List<T>();
                map[k] = bucket;
            }
            bucket.Add(item);
        }

        public void Query(double x, double z, double r, List<T> found)
        {
            int x0 = (int)Math.Floor((x - r) / cell), x1 = (int)Math.Floor((x + r) / cell);
            int z0 = (int)Math.Floor((z - r) / cell), z1 = (int)Math.Floor((z + r) / cell);
            var seen = new HashSet<T>();
            for (int ix = x0; ix <= x1; ix++)
            {
                for (int iz = z0; iz <= z1; iz++)
                {
                    List<T> bucket;
                    if (!map.TryGetValue(Key(ix, iz), out bucket)) continue;
                    foreach (T item in bucket)
                    {
                        if (seen.Add(item)) found.Add(item);
                    }
                }
            }
        }
    }
}
