namespace Vysota
{
    public sealed class TitleView : DeckView
    {
        public PolaroidButton Play => Cards[0];
        public PolaroidButton Settings => Cards[1];
        public PolaroidButton Credits => Cards[2];
        public PolaroidButton Quit => Cards[3];
    }
}
