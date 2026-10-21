using System.Windows;

namespace Kadr.App.Editor;

/// <summary>
/// Размещение панелей редактора вокруг выделенной области. Панели не перекрывают ни саму область,
/// ни друг друга: у края экрана перебираются положения со всех четырёх сторон, а панель действий
/// дополнительно умеет обходить выбранное место панели инструментов. Внутрь области панели уходят
/// только когда снаружи места не осталось (например, выделен весь экран).
///
/// Стоимость варианта: перекрытие (в пикселях площади) важнее стороны, сторона важнее смещения
/// от привычного места.
/// </summary>
public static class PanelPlacer
{
    private const double Gap = 6;
    private const double OverlapWeight = 1000;
    private const double SideWeight = 3000;
    private const int InsideRank = 10;

    private enum Side { Below, Above, Right, Left, Inside }

    private static readonly Side[] ToolbarOrder = { Side.Below, Side.Above, Side.Right, Side.Left, Side.Inside };
    private static readonly Side[] ActionOrder = { Side.Right, Side.Left, Side.Below, Side.Above, Side.Inside };

    private readonly record struct Candidate(Point Position, int SideRank, double Offset);

    public static (Point Toolbar, Point Action) Place(Rect area, Size toolbar, Size action, Size window)
    {
        var bounds = new Rect(0, 0, Math.Max(1, window.Width), Math.Max(1, window.Height));
        var toolbarCandidates = Candidates(area, toolbar, bounds, ToolbarOrder, obstacle: null);

        var best = (Cost: double.MaxValue, Toolbar: toolbarCandidates[0].Position, Action: new Point());
        foreach (var t in toolbarCandidates)
        {
            var toolbarRect = new Rect(t.Position, toolbar);
            double toolbarCost = Cost(t, Overlap(toolbarRect, area));
            if (toolbarCost >= best.Cost) continue;   // остальные слагаемые неотрицательны

            foreach (var a in Candidates(area, action, bounds, ActionOrder, toolbarRect))
            {
                var actionRect = new Rect(a.Position, action);
                double cost = toolbarCost + Cost(a, Overlap(actionRect, area) + Overlap(actionRect, toolbarRect));
                if (cost < best.Cost) best = (cost, t.Position, a.Position);
            }
        }
        return (best.Toolbar, best.Action);
    }

    private static double Cost(Candidate c, double overlap) => OverlapWeight * overlap + SideWeight * c.SideRank + c.Offset;

    /// <summary>Положения панели вокруг прямоугольника в порядке предпочтения; каждое прижато к экрану.</summary>
    private static List<Candidate> Candidates(Rect anchor, Size size, Rect bounds, Side[] order, Rect? obstacle)
    {
        var list = new List<Candidate>(24);
        for (int rank = 0; rank < order.Length; rank++)
        {
            var side = order[rank];
            int sideRank = side == Side.Inside ? InsideRank : rank;
            Point? ideal = null;
            foreach (var p in SidePositions(anchor, size, side, obstacle))
            {
                ideal ??= p;                                  // привычное место этой стороны
                var position = Clamp(p, size, bounds);
                double offset = Math.Abs(position.X - ideal.Value.X) + Math.Abs(position.Y - ideal.Value.Y);
                Add(list, new Candidate(position, sideRank, offset));
            }
        }
        return list;
    }

    private static IEnumerable<Point> SidePositions(Rect anchor, Size size, Side side, Rect? obstacle)
    {
        switch (side)
        {
            case Side.Below:
            case Side.Above:
            {
                double y = side == Side.Below ? anchor.Bottom + Gap : anchor.Top - Gap - size.Height;
                foreach (var x in new[] { anchor.Right - size.Width, anchor.Left, anchor.Left + (anchor.Width - size.Width) / 2 })
                    yield return new Point(x, y);
                if (obstacle is { } o)   // в обход соседней панели по горизонтали
                {
                    yield return new Point(o.Right + Gap, y);
                    yield return new Point(o.Left - Gap - size.Width, y);
                }
                break;
            }
            case Side.Right:
            case Side.Left:
            {
                double x = side == Side.Right ? anchor.Right + Gap : anchor.Left - Gap - size.Width;
                foreach (var y in new[] { anchor.Top, anchor.Bottom - size.Height, anchor.Top + (anchor.Height - size.Height) / 2 })
                    yield return new Point(x, y);
                if (obstacle is { } o)   // в обход соседней панели по вертикали
                {
                    yield return new Point(x, o.Bottom + Gap);
                    yield return new Point(x, o.Top - Gap - size.Height);
                }
                break;
            }
            default:
                yield return new Point(anchor.Right - size.Width - Gap, anchor.Bottom - size.Height - Gap);
                yield return new Point(anchor.Left + Gap, anchor.Bottom - size.Height - Gap);
                yield return new Point(anchor.Right - size.Width - Gap, anchor.Top + Gap);
                yield return new Point(anchor.Left + Gap, anchor.Top + Gap);
                break;
        }
    }

    private static void Add(List<Candidate> list, Candidate c)
    {
        foreach (var e in list)
            if (Math.Abs(e.Position.X - c.Position.X) < 0.5 && Math.Abs(e.Position.Y - c.Position.Y) < 0.5) return;
        list.Add(c);
    }

    private static double Overlap(Rect a, Rect b)
    {
        var i = Rect.Intersect(a, b);
        return i.IsEmpty ? 0 : i.Width * i.Height;
    }

    private static Point Clamp(Point p, Size size, Rect bounds)
    {
        var x = Math.Max(bounds.Left, Math.Min(p.X, bounds.Right - size.Width));
        var y = Math.Max(bounds.Top, Math.Min(p.Y, bounds.Bottom - size.Height));
        return new Point(Math.Round(x), Math.Round(y));
    }
}
