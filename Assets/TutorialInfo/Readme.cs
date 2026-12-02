using System;
using UnityEngine;
using UnityEngine.UIElements;

// Este arquivo pertence ao tutorial que acompanha o template do Unity. Ele guarda título, ícone e seções para a página de apresentação no Inspector.
public class Readme : ScriptableObject
{
    public StyleSheet commonStyle;
    public StyleSheet darkStyle;
    public StyleSheet lightStyle;
    public Texture2D icon;
    public string title;
    public Section[] sections;

    [Serializable]
    public class Section
    {
        public string heading, text, linkText, url;
    }
}
