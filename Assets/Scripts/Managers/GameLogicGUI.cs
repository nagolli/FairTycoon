public partial class GameLogic
{

    public MapController mapController;

    public void SetMapController(MapController arg)
    {
        mapController = arg;
    }

    public void updateGUI()
    {
        if (mapController)
            mapController.UpdateCities();
    }

}