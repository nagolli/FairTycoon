using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class MapController : MonoBehaviour
{
    [SerializeField] private CityView cityPrefab;

    private GameLogic gameLogic;
    private Dictionary<Town, CityView> allCities = new Dictionary<Town, CityView>();

    public Town GetTownByCityView(CityView cityView)
    {
        return allCities.FirstOrDefault(kv => kv.Value == cityView).Key;
    }

    private void Start()
    {
        gameLogic = GameManager.gameLogic;
        if (gameLogic == null)
        {
            buildTestData();
        }
        gameLogic.SetMapController(this);

        for (int i = 0; i < gameLogic.countryInfo.towns.Count(); i++)
        {
            Town town = gameLogic.countryInfo.towns[i];
            Vector3 pos = new Vector3(
                town.x - gameLogic.countryInfo.width / 2,
                town.y - gameLogic.countryInfo.height / 2,
                0);

            CityView city = Instantiate(cityPrefab, pos, Quaternion.identity);
            city.Initialize(town, gameLogic);
            allCities.Add(town, city);
        }
    }

    public void UpdateCities()
    {
        for (int i = 0; i < allCities.Keys.Count(); i++)
        {
            Town town = gameLogic.countryInfo.towns[i];
            allCities[town].update();
        }
    }

    private void buildTestData()
    {
        Debug.LogWarning("No hay GameLogic para MapController. Ejecutando con datos de test.");
        DataManager.Load();
        gameLogic = new GameLogic();
        gameLogic.SetMapController(this);
        gameLogic.SetTestingValues();
        GameManager.gameLogic = gameLogic;
    }
}
