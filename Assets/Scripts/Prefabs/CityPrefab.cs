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

    private Camera cam => Camera.main;
    public Town town;

    private void Awake()
    {
        cityName = GetComponentInChildren<TMP_Text>();
    }

    public void Initialize(Town city)
    {
        town = city;
        cityName.text = city.name + " (" + city.getShortPopulation() + ")";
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
}