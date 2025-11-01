package com.nukebox.truecallerbridge;


import android.content.Intent;
import com.nukebox.games.NukeboxUnityPlayerGameActivity;
import com.unity3d.player.UnityPlayerGameActivity;


public class CustomUnityPlayerActivity extends NukeboxUnityPlayerGameActivity {
   @Override
   protected void onActivityResult(int requestCode, int resultCode, Intent data) {
       super.onActivityResult(requestCode, resultCode, data);
       TrueCallerBridge.getInstance().onActivityResult(requestCode, resultCode, data);
   }
}
