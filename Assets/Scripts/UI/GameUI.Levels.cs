// Level tanlash ekrani yo'q: o'yinchi navbatdagi levelni o'ynaydi.
public sealed partial class GameUI
{
    private void OnLevel(int number)
    {
        session.StartLevel(number);
        ShowGame();
    }
}
