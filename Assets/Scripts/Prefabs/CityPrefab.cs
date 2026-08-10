using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;


public class CityView : MonoBehaviour
{

    [SerializeField] private TMP_Text cityName;
    [SerializeField] private float zoomTextSpeed = 2000f;
    [SerializeField] private SpriteRenderer circleRenderer;
    [SerializeField] private SpriteRenderer selfRenderer;
    static float radiusMultiplier = 0.01f;

    private Camera cam => Camera.main;
    public Town town;

    private void Awake()
    {
        if (cityName == null)
            cityName = GetComponentInChildren<TMP_Text>();
    }

    public void Initialize(Town city, GameLogic game)
    {
        this.town = city;
        update();

        float radius = (float)city.minDistance * radiusMultiplier;

        if (circleRenderer)
        {
            circleRenderer.sortingLayerName = "Cities";
            circleRenderer.sortingOrder = -1;
            circleRenderer.transform.localScale = new Vector3(radius, radius, 1f);
        }
        DrawRoads(game);
    }

    private void Update()
    {
        ZoomManagement();
    }

    private void ZoomManagement()
    {
        if (cityName)
        {
            cityName.enabled = cam.orthographicSize < 300;
            if (cam && cityName.enabled)
            {
                float scale = cam.orthographicSize / zoomTextSpeed;
                cityName.transform.localScale = Vector3.one * scale;
            }
        }
    }

    public void DrawRoads(GameLogic gameLogic)
    {
        var line = GetComponent<LineRenderer>();
        int i = 0;
        List<Town> towns = town.neighbors.Values.Where((Town t) => t.index > town.index).ToList();
        line.positionCount = towns.Count * 2;
        foreach (var neighbor in towns)
        {
            line.SetPosition(i, new Vector3(
                town.x - gameLogic.countryInfo.width / 2,
                town.y - gameLogic.countryInfo.height / 2,
                1));
            line.SetPosition(i + 1, new Vector3(
                neighbor.x - gameLogic.countryInfo.width / 2,
                neighbor.y - gameLogic.countryInfo.height / 2,
                1));
            i = i + 2;
        }
    }

    internal void update()
    {
        if (cityName != null)
            cityName.text = town.name + " (" + town.getShortPopulation() + ")";
    }
}