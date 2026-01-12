using UnityEngine;

public class uihowtoplay_Unbreakable : UICanvas_Unbreakable
{
    public void back()
    {
        UIManager_Unbreakable.Instance.EnableHowToPlay(false);
        UIManager_Unbreakable.Instance.EnableHome(true);
       
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
}
