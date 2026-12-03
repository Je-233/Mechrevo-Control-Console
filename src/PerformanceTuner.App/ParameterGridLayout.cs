namespace PerformanceTuner.App;

public static class ParameterGridLayout
{
    public static (int Column, int HeaderRow, int InputRow) GetCell(double width, int fieldIndex)
    {
        if (fieldIndex is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(fieldIndex));
        return width < 600 ? (0, 2 * fieldIndex, 2 * fieldIndex + 1) : (fieldIndex, 0, 1);
    }
}
