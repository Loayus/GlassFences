namespace GlassFences.Services;

/// <summary>
/// Recognises double clicks from a stream of button presses, with the same rules as Windows: the second press must
/// come within the double-click time and inside the double-click rectangle centred on the first press.
/// </summary>
internal sealed class DoubleClickDetector
{
    private readonly uint _maximumInterval;
    private readonly int _maximumDistanceX;
    private readonly int _maximumDistanceY;
    private bool _hasPendingClick;
    private int _lastX;
    private int _lastY;
    private uint _lastTime;

    /// <param name="maximumInterval">Double-click time, in milliseconds.</param>
    /// <param name="rectangleWidth">Width of the double-click rectangle, in pixels.</param>
    /// <param name="rectangleHeight">Height of the double-click rectangle, in pixels.</param>
    public DoubleClickDetector(uint maximumInterval, int rectangleWidth, int rectangleHeight)
    {
        _maximumInterval = maximumInterval;
        _maximumDistanceX = Math.Max(1, rectangleWidth / 2);
        _maximumDistanceY = Math.Max(1, rectangleHeight / 2);
    }

    /// <summary>
    /// Records a press and returns true when it completes a double click. A third press starts a new sequence, so
    /// a triple click is reported only once.
    /// </summary>
    /// <param name="time">Press time in milliseconds, as given by Windows (it wraps around after 49.7 days).</param>
    public bool RegisterPress(int x, int y, uint time)
    {
        bool isDoubleClick = _hasPendingClick
            && unchecked(time - _lastTime) <= _maximumInterval
            && Math.Abs(x - _lastX) <= _maximumDistanceX
            && Math.Abs(y - _lastY) <= _maximumDistanceY;

        _hasPendingClick = !isDoubleClick;
        _lastX = x;
        _lastY = y;
        _lastTime = time;
        return isDoubleClick;
    }
}
