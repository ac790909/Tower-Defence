using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BaseHP : MonoBehaviour
{
    public static BaseHP Instance;
    [Header("基地生命值")]
    public float baseHP = 3;
    private void Awake()
    {
        Instance = this;
    }
}
