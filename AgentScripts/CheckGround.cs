using UnityEngine;

public static class CheckGround
{
    public static string Run()
    {
        var ground = GameObject.Find("Ground");
        if (ground == null) return "No Ground found";
        return $"Name: {ground.name}, localScale: {ground.transform.localScale}, lossyScale: {ground.transform.lossyScale}, isStatic: {ground.isStatic}, parent: {(ground.transform.parent != null ? ground.transform.parent.name : "none")}";
    }
}
