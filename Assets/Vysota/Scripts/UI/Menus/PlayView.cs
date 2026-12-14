namespace Vysota
{
    public sealed class PlayView : DeckView
    {
        public PolaroidButton Solo => Cards[0];
        public PolaroidButton Host => Cards[1];
        public PolaroidButton Join => Cards[2];
    }
}
