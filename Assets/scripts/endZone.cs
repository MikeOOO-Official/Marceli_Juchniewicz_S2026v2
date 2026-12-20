using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class endZone : MonoBehaviour
{

    [SerializeField] private bool isWinZone;
    [SerializeField] private pauseMenu menu;

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (menu == null)
        {
            Debug.LogWarning("Nie podpiêto skryptu pauseMenu w " + gameObject.name);
            return;
        }

        if (isWinZone)
        {
            menu.ShowWinScreen();
        }
        else
        {
            menu.ShowFailScreen();
        }

    }
}
