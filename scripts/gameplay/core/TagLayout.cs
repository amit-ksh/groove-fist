using System;

namespace RoninRumble.Gameplay.Core;

/// <summary>
/// GDD 6 tag layout in screen space. Boxes are centred on their anchor. The targeted tag never moves; the others,
/// nearest first, take the smallest vertical shift (up to <see cref="MaxShift"/>) that clears every tag already placed.
/// Everything is clamped inside the screen margin. Beyond <see cref="FullTags"/> nearest enemies, tags go compact.
/// Works on caller-owned arrays so it allocates nothing per frame.
/// </summary>
public static class TagLayout
{
    public const int FullTags = 4;
    public const float MaxShift = 48f;
    public const float ShiftStep = 6f;
    public const float ScreenMargin = 24f;

    public struct Box
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;
        public float Distance;
        public bool Targeted;

        /// <summary>Output: where the box ends up, relative to its anchor.</summary>
        public float OffsetX;
        public float OffsetY;
        public bool Compact;
    }

    /// <summary>Marks which tags show in full: the targeted one and the <see cref="FullTags"/> nearest.</summary>
    public static void ChooseCompact(Box[] boxes, int count)
    {
        for (var index = 0; index < count; index++)
        {
            var nearer = 0;
            for (var other = 0; other < count; other++)
            {
                if (other != index && (boxes[other].Distance < boxes[index].Distance ||
                                       boxes[other].Distance == boxes[index].Distance && other < index))
                {
                    nearer++;
                }
            }

            boxes[index].Compact = !boxes[index].Targeted && nearer >= FullTags;
        }
    }

    /// <param name="order">Scratch array of at least <paramref name="count"/> entries.</param>
    public static void Solve(Box[] boxes, int count, int[] order, float screenWidth, float screenHeight)
    {
        if (count > boxes.Length || count > order.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        // Targeted first, then nearest first (insertion sort: at most eight tags).
        for (var index = 0; index < count; index++)
        {
            order[index] = index;
        }

        for (var index = 1; index < count; index++)
        {
            var current = order[index];
            var slot = index - 1;
            while (slot >= 0 && Before(boxes[current], boxes[order[slot]]))
            {
                order[slot + 1] = order[slot];
                slot--;
            }

            order[slot + 1] = current;
        }

        for (var placed = 0; placed < count; placed++)
        {
            ref var box = ref boxes[order[placed]];
            box.OffsetX = Clamp(box.X, box.Width, screenWidth) - box.X;
            box.OffsetY = Clamp(box.Y, box.Height, screenHeight) - box.Y;
            if (box.Targeted || placed == 0)
            {
                continue;
            }

            var bestShift = 0f;
            var bestOverlap = float.MaxValue;
            for (var step = 0; step <= 2 * (int)(MaxShift / ShiftStep); step++)
            {
                // 0, -6, +6, -12, +12 ...: prefer moving up, away from the enemy's body.
                var shift = (step + 1) / 2 * ShiftStep * (step % 2 == 1 ? -1f : 1f);
                var overlap = Overlap(boxes, order, placed, box, box.OffsetY + shift);
                if (overlap < bestOverlap)
                {
                    bestOverlap = overlap;
                    bestShift = shift;
                    if (overlap <= 0f)
                    {
                        break;
                    }
                }
            }

            box.OffsetY += bestShift;
        }
    }

    private static bool Before(in Box first, in Box second) =>
        first.Targeted != second.Targeted ? first.Targeted : first.Distance < second.Distance;

    private static float Overlap(Box[] boxes, int[] order, int placed, in Box box, float offsetY)
    {
        var total = 0f;
        for (var index = 0; index < placed; index++)
        {
            ref readonly var other = ref boxes[order[index]];
            var width = MathF.Min(box.X + box.OffsetX + box.Width / 2f, other.X + other.OffsetX + other.Width / 2f) -
                        MathF.Max(box.X + box.OffsetX - box.Width / 2f, other.X + other.OffsetX - other.Width / 2f);
            var height = MathF.Min(box.Y + offsetY + box.Height / 2f, other.Y + other.OffsetY + other.Height / 2f) -
                         MathF.Max(box.Y + offsetY - box.Height / 2f, other.Y + other.OffsetY - other.Height / 2f);
            if (width > 0f && height > 0f)
            {
                total += width * height;
            }
        }

        return total;
    }

    private static float Clamp(float centre, float size, float screen)
    {
        var half = size / 2f;
        var low = ScreenMargin + half;
        var high = screen - ScreenMargin - half;
        return low > high ? screen / 2f : Math.Clamp(centre, low, high);
    }
}
