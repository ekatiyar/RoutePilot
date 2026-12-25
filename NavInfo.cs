public class NavigationInfo
{
    public GTA.Math.Vector3? Corner { get; set; }
    public int Direction => Turn == 6 ? 3 : Turn == 7 ? 4 : Turn;
    public int Turn { get; set; }
    public float Distance { get; set; }
}