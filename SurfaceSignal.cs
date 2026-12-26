internal static class SurfaceSignal
{
    // The level evaluator sums clean and soap independently. Both can be present.
    internal static int Strength(int clean,int soap,int initial,bool rinse)
        =>rinse?soap:initial-clean;
}
