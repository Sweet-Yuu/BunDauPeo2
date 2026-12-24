#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Hình học bàn 6×6. Tập ô là ulong, bit thứ n là ô n: duyệt luôn theo ô tăng dần nên thứ tự nước đi cố định.
    public static class ChessBoard
    {
        public const int Size = 6;
        public const int Cells = Size * Size;

        // 0–3 thẳng, 4–7 chéo.
        private static readonly int[] StepColumn = { 1, -1, 0, 0, 1, -1, 1, -1 };
        private static readonly int[] StepRow = { 0, 0, 1, -1, 1, 1, -1, -1 };

        public static int Cell(int column, int row) => row * Size + column;
        public static int Column(int cell) => cell % Size;
        public static int Row(int cell) => cell / Size;
        public static int Distance(int a, int b) => Math.Max(Math.Abs(Column(a) - Column(b)), Math.Abs(Row(a) - Row(b)));

        // Hàng đầu của một bên; cũng là hàng phong cấp của Tốt bên kia.
        public static int HomeRow(int side) => side == (int)ChessSide.Player ? 0 : Size - 1;

        internal static ulong Bit(int cell) => 1UL << cell;
        internal static bool Has(ulong cells, int cell) => (cells & Bit(cell)) != 0;

        internal static ulong At(int column, int row) =>
            column >= 0 && column < Size && row >= 0 && row < Size ? Bit(Cell(column, row)) : 0;

        // Tính sẵn vì AI hỏi hàng chục nghìn lần mỗi trận: ô kế theo hướng (-1 là ra ngoài) và ô vuông quanh một ô.
        private static readonly int[] NextCell = BuildNextCell();
        private static readonly ulong[] Squares = BuildSquares();

        private static int[] BuildNextCell()
        {
            var next = new int[Cells * 8];
            for (var cell = 0; cell < Cells; cell++)
                for (var d = 0; d < 8; d++)
                {
                    var column = Column(cell) + StepColumn[d];
                    var row = Row(cell) + StepRow[d];
                    next[cell * 8 + d] = At(column, row) == 0 ? -1 : Cell(column, row);
                }
            return next;
        }

        private static ulong[] BuildSquares()
        {
            var squares = new ulong[Cells * Size];
            for (var center = 0; center < Cells; center++)
                for (var radius = 0; radius < Size; radius++)
                    for (var cell = 0; cell < Cells; cell++)
                        if (Distance(center, cell) <= radius) squares[center * Size + radius] |= Bit(cell);
            return squares;
        }

        // limit 0 là không giới hạn. Tia dừng ở quân chắn đầu tiên và gồm cả ô đó.
        private static ulong Rays(int from, int first, int last, int limit, ulong blockers)
        {
            ulong cells = 0;
            for (var d = first; d <= last; d++)
            {
                var cell = NextCell[from * 8 + d];
                for (var i = 1; cell >= 0; i++)
                {
                    cells |= Bit(cell);
                    if (i == limit || Has(blockers, cell)) break;
                    cell = NextCell[cell * 8 + d];
                }
            }
            return cells;
        }

        internal static ulong Straight(int from, int limit, ulong blockers) => Rays(from, 0, 3, limit, blockers);
        internal static ulong Diagonal(int from, int limit, ulong blockers) => Rays(from, 4, 7, limit, blockers);

        // radius 0 là cả bàn.
        internal static ulong Square(int center, int radius) =>
            Squares[center * Size + (radius == 0 ? Size - 1 : Math.Min(radius, Size - 1))];

        internal static ulong KnightJumps(int from)
        {
            ulong cells = 0;
            for (var d = 4; d <= 7; d++)
                cells |= At(Column(from) + StepColumn[d] * 2, Row(from) + StepRow[d]) | At(Column(from) + StepColumn[d], Row(from) + StepRow[d] * 2);
            return cells;
        }

        internal static List<int> ToList(ulong cells)
        {
            var list = new List<int>();
            for (var cell = 0; cell < Cells; cell++)
                if (Has(cells, cell)) list.Add(cell);
            return list;
        }
    }
}
