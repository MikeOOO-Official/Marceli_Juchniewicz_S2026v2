using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;

public class animScriptController : MonoBehaviour
{

    Animator animator;
    int isWalkingHash;
    int isRunningHash;


    // Start is called before the first frame update
    void Start()
    {
        animator = GetComponent<Animator>();
        isWalkingHash = Animator.StringToHash("isWalking");
        isRunningHash = Animator.StringToHash("isRunning");
    }

    // Update is called once per frame
    void Update()
    {
        bool isRunning = animator.GetBool(isRunningHash);
        bool isWalking = animator.GetBool(isWalkingHash);
        bool rightPressed = Input.GetKey("a");
        bool leftPressed = Input.GetKey("d");
        bool runPressed = Input.GetKey("left shift");

        if (!isWalking && leftPressed)
        {

            animator.SetBool(isWalkingHash, true);
        }

        if (isWalking && !leftPressed)
        {

            animator.SetBool(isWalkingHash, false);

        }

        if (!isRunning && (runPressed && leftPressed))
        {

            animator.SetBool(isRunningHash, true);

        }

        if (isRunning && (!runPressed || !leftPressed))
        {

            animator.SetBool(isRunningHash, false);

        }



    }
}
