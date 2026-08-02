using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

public class MapController : MonoBehaviour
{
    [SerializeField] private CityView cityPrefab;

    private GameLogic gameLogic;

    private void Start()
    {
        gameLogic = GameManager.gameLogic;

        //Test data
        if (GameManager.gameLogic == null) buildTestData();

        foreach (Town town in gameLogic.countryInfo.towns)
        {

            CityView city = Instantiate(
                cityPrefab,
                new Vector3(town.x - gameLogic.countryInfo.width / 2, town.y - gameLogic.countryInfo.height / 2, 0),
                Quaternion.identity);
            city.Initialize(town);

        }
    }

    private void buildTestData()
    {
        Debug.LogWarning("No hay GameLogic para MapController. Ejecutando con datos de test.");
        DataManager.Load();
        gameLogic = new GameLogic();
        gameLogic.SetTestingValues();
    }
}
