using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] AudioSource musicSource;

    public AudioClip scene2; 

    private void Start(){
        musicSource.clip = scene2;
        musicSource.Play();
    }

}
