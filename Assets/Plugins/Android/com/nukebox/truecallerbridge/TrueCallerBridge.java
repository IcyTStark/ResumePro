package com.nukebox.truecallerbridge;


import android.app.Activity;
import android.content.Intent;
import com.unity3d.player.UnityPlayer;


public class TrueCallerBridge {
   private static TrueCallerBridge instance;


   public static TrueCallerBridge getInstance() {
       if (instance == null) {
           instance = new TrueCallerBridge();
       }
       return instance;
   }


   // Call this from your custom UnityPlayerActivity's onActivityResult
   public void onActivityResult(int requestCode, int resultCode, Intent data) {
       if (requestCode == 1001) {
           String status = data != null ? data.getStringExtra("Status") : "";
           String accessToken = data != null ? data.getStringExtra("AccessToken") : "";
           String refreshToken = data != null ? data.getStringExtra("RefreshToken") : "";
            String profileData = data != null ? data.getStringExtra("profileData") : "";
            String result = data != null ? data.getStringExtra("result") : "";


            String combined = status + "," + accessToken + "," + refreshToken + ","+profileData+","+result;
           UnityPlayer.UnitySendMessage("truecaller", "OnTrueCallerActivityResult", combined);
       }
   }
}
