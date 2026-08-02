using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;


public class GameManager : MonoBehaviour
{
    public static GameLogic gameLogic;

    //Se inicializa en boot
    void Start()
    {
        Debug.Log("Juego iniciado");
        DataManager.Load();


        int seed = Random.Range(0, 999999999);
        gameLogic = new GameLogic(new GameOptions
        {
            seed = 0,
            countryId = CountryId.ES,
            width = 1000,
            height = 1000,
            minTowns = 3,
            maxTowns = 5,
            steepness = 0.5
        });
        SceneManager.LoadScene("01-Map");
    }
}