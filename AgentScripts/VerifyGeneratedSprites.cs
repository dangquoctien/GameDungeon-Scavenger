using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

public static class VerifyGeneratedSprites
{
    private static async Task Advance(int frames)
    {
        int start=Time.frameCount;var watch=System.Diagnostics.Stopwatch.StartNew();
        while(Time.frameCount<start+frames){if(watch.ElapsedMilliseconds>5000)throw new Exception("Player loop stalled.");await Task.Delay(15);}
    }
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var roots=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        var active=roots.ToDictionary(r=>r,r=>r.activeSelf);
        foreach(var root in roots)if(root.name.StartsWith("DungeonRoom")||root.name=="Player_Cleaner404")root.SetActive(false);
        GameManager.Instance?.SetState(GameState.Playing);
        var report=new Dictionary<string,object>();
        try {
            int index=0;
            foreach(var name in new[]{"Knight","Rogue","Witch","Assassin"}) {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/PF_Player_"+name+".prefab");
                var g=UnityEngine.Object.Instantiate(prefab,new Vector3(2000+index++*100,2000,0),Quaternion.identity);
                try {
                    var movement=g.GetComponent<PlayerController>();var animator=g.GetComponent<Animator>();var sr=g.GetComponent<SpriteRenderer>();
                    var states=new List<string>();
                    var vectors=new[]{Vector2.down,Vector2.left,Vector2.right,Vector2.up};
                    var directions=new[]{"Down","Left","Right","Up"};
                    for(int i=0;i<4;i++) {
                        movement.SetMovementInput(vectors[i]);await Advance(8);
                        if(!sr.sprite.name.StartsWith(directions[i]+"_"))throw new Exception(name+" wrong direction "+sr.sprite.name);
                        if(sr.flipX)throw new Exception(name+" double-flipped direction");
                        if(sr.sprite.bounds.size.y<1f||sr.sprite.bounds.size.y>2f)throw new Exception(name+" incorrect world scale");
                        var observed=new HashSet<string>();
                        for(int f=0;f<12;f++){await Advance(3);observed.Add(sr.sprite.name);}
                        if(observed.Count<3)throw new Exception(name+" walking animation frozen");
                        movement.SetMovementInput(Vector2.zero);await Advance(8);
                        if(!animator.GetCurrentAnimatorStateInfo(0).IsName("Idle_"+directions[i]))throw new Exception(name+" idle direction mismatch");
                        states.Add(directions[i]+": animated + idle OK");
                    }
                    animator.SetBool("Dead",true);await Advance(40);
                    if(!sr.sprite.name.StartsWith("Death_"))throw new Exception(name+" death sprite mismatch");
                    var weapons=g.GetComponent<DungeonCleaner.Combat.SoulKnightWeapon>();
                    if(weapons.inventory.Any(w=>w.weaponSprite==null||!AssetDatabase.GetAssetPath(w.weaponSprite).Contains("Art/Weapons/Generated/")))throw new Exception(name+" old weapon artwork");
                    report[name]=new{directions=states,death=true,weapons=true};
                }finally{UnityEngine.Object.Destroy(g);}
            }
            report["success"]=true;
            return Newtonsoft.Json.JsonConvert.SerializeObject(report);
        }finally{foreach(var root in roots)if(root!=null)root.SetActive(active[root]);}
    }
}
