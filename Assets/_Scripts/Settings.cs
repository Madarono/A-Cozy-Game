using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class Settings : MonoBehaviour
{
    public static Settings instance {get; private set;}
    
    [Header("Desktop Controls")]
    public KeyCode jump = KeyCode.Space;

    void Awake()
    {
        instance = this;
    }
}