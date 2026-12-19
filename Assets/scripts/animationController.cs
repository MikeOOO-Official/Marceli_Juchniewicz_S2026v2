using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;

public class animScriptController : MonoBehaviour
{

    Animator animator;
    int isWalkingHash;
    int isRunningHash;
    private float move;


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
        move = Input.GetAxisRaw("Horizontal");
        bool isRunning = animator.GetBool(isRunningHash);
        bool isWalking = animator.GetBool(isWalkingHash);    
        bool runPressed = Input.GetKey(KeyCode.LeftShift);
        
        if (!isWalking && move != 0)
        {

            animator.SetBool(isWalkingHash, true);
        }
     
        if (isWalking && move == 0)
        {

            animator.SetBool(isWalkingHash, false);

        }
       

        if (!isRunning && (runPressed && move != 0))
        {

            animator.SetBool(isRunningHash, true);

        }

        if (isRunning && (!runPressed || move == 0))
        {

            animator.SetBool(isRunningHash, false);

        }



    }

    

}
