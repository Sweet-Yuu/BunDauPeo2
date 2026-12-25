using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Tìm đường cho khách trên sàn 16×16 (BFS, 4 hướng). Dùng lại bộ đệm nên không cấp phát; chỉ gọi từ luồng chính.
    public static class GuestPath
    {
        private const int Size = CafeLayout.FloorSize;
        private static readonly int[] CameFrom = new int[Size * Size];
        private static readonly int[] Queue = new int[Size * Size];

        // path: các ô từ sau from tới to. Ô to bị chặn vẫn tới được (ghế của khách), ô from bị chặn vẫn đi ra được. false = không còn lối, path rỗng.
        public static bool TryFind(bool[] blocked, Vector2Int from, Vector2Int to, List<Vector2Int> path)
        {
            path.Clear();
            if (!Inside(from) || !Inside(to)) return false;
            int start = Index(from), goal = Index(to);
            if (start == goal) return true;

            // Tìm ngược từ đích để lần theo CameFrom là ra đúng thứ tự đi.
            Array.Fill(CameFrom, -1);
            CameFrom[goal] = goal;
            Queue[0] = goal;
            int head = 0, tail = 1;
            while (head < tail)
            {
                var at = Queue[head++];
                var cell = new Vector2Int(at % Size, at / Size);
                for (var i = 0; i < 4; i++)
                {
                    var next = cell + (i switch { 0 => Vector2Int.left, 1 => Vector2Int.right, 2 => Vector2Int.up, _ => Vector2Int.down });
                    if (!Inside(next)) continue;
                    var index = Index(next);
                    if (CameFrom[index] >= 0) continue;
                    if (index == start)
                    {
                        CameFrom[start] = at;
                        for (var step = at; ; step = CameFrom[step])
                        {
                            path.Add(new Vector2Int(step % Size, step / Size));
                            if (step == goal) return true;
                        }
                    }

                    if (blocked[index]) continue;
                    CameFrom[index] = at;
                    Queue[tail++] = index;
                }
            }

            return false;
        }

        private static bool Inside(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Size && c.y < Size;
        private static int Index(Vector2Int c) => c.y * Size + c.x;
    }
}
