namespace Vysota
{
    public sealed class HatcheryController
    {
        internal HatcheryController(FarmClient client)
        {
            client.Interactions.Register<FishPen>((w,p,target,hit)=>
            {
                string hint=client.Interactions.Offer(w,p,Requests.MountAtPen(target.Id),Control.Interact);
                return client.WorksControls.Packing(w,p,target.Id,hint);
            });
        }
    }
}
