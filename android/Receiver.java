package sk.biketrek.broker;

import android.app.*;
import android.content.*;
import android.media.AudioAttributes;
import android.os.*;
import java.net.*;
import java.io.*;
import java.util.Arrays;
import org.json.*;

public class Receiver extends Service {
    static volatile String state = "Príjem vypnutý", answer = "";
    static volatile long until;
    private static final long LIMIT = 4 * 3600000L;
    private volatile Thread worker;
    private PowerManager.WakeLock wake;
    private final Handler timer = new Handler(Looper.getMainLooper());
    private final Runnable finish = () -> stopSelf();

    public IBinder onBind(Intent intent) { return null; }

    static void buzz(Context context, String letters) {
        if (letters.isEmpty() || !letters.matches("[A-H]{1,8}")) return;
        long[] times = new long[128];
        int n = 0;
        for (char c : letters.toCharArray()) {
            for (int i = 0; i <= c - 'A'; ++i) {
                times[n] = n == 0 ? 0 : (i == 0 ? 1100 : 170);
                ++n;
                times[n++] = 220;
            }
        }
        Vibrator v = context.getSystemService(Vibrator.class);
        if (v != null && v.hasVibrator())
            v.vibrate(VibrationEffect.createWaveform(Arrays.copyOf(times,n),-1),
                new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_NOTIFICATION).build());
    }

    public int onStartCommand(Intent intent, int flags, int id) {
        if ("STOP".equals(intent.getAction())) { stopSelf(); return START_NOT_STICKY; }
        NotificationManager nm = getSystemService(NotificationManager.class);
        nm.createNotificationChannel(new NotificationChannel("receiver","Príjem",NotificationManager.IMPORTANCE_LOW));
        int options = PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_UPDATE_CURRENT;
        PendingIntent open = PendingIntent.getActivity(this,0,new Intent(this,Main.class),options);
        PendingIntent stop = PendingIntent.getService(this,1,new Intent(this,Receiver.class).setAction("STOP"),options);
        startForeground(1,new Notification.Builder(this,"receiver")
            .setSmallIcon(android.R.drawable.stat_notify_sync)
            .setContentTitle("Service Broker").setContentText("Príjem je zapnutý")
            .setContentIntent(open).setOngoing(true)
            .addAction(new Notification.Action.Builder((android.graphics.drawable.Icon)null,"Zastaviť",stop).build())
            .build());
        if (worker != null) worker.interrupt();
        if (wake != null && wake.isHeld()) wake.release();
        wake = getSystemService(PowerManager.class).newWakeLock(PowerManager.PARTIAL_WAKE_LOCK,"broker:receive");
        wake.acquire(LIMIT);
        timer.removeCallbacks(finish);
        timer.postDelayed(finish,LIMIT);
        String token = intent.getStringExtra("key");
        answer = "";
        state = "Pripájam…";
        worker = new Thread(() -> receive(token,id));
        worker.start();
        return START_NOT_STICKY;
    }

    private void receive(String token,int id) {
        String previous = "";
        Thread self = Thread.currentThread();
        while (worker == self && !self.isInterrupted()) {
            HttpURLConnection conn = null;
            try {
                conn = (HttpURLConnection)new URL("https://hub.biketrek.sk/broker/result").openConnection();
                conn.setInstanceFollowRedirects(false);
                conn.setConnectTimeout(10000);
                conn.setReadTimeout(30000);
                conn.setUseCaches(false);
                conn.setRequestProperty("Authorization","Bearer " + token);
                if (!previous.isEmpty()) conn.setRequestProperty("X-Last-Result",previous);
                int status = conn.getResponseCode();
                if (worker != self) return;
                if (status == 401 || status == 403) {
                    state = "Neplatný kód na čítanie";
                    stopSelf(id);
                    return;
                }
                if (status != 200) throw new IOException();
                StringBuilder body = new StringBuilder();
                try (Reader r = new InputStreamReader(conn.getInputStream(),"UTF-8")) {
                    char[] buf = new char[2048];
                    int count;
                    while ((count = r.read(buf)) != -1) {
                        body.append(buf,0,count);
                        if (body.length() > 65536) throw new IOException();
                    }
                }
                if (worker != self) return;
                if ("null".equals(body.toString())) {
                    previous = "-";
                    answer = "";
                } else {
                    JSONObject obj = new JSONObject(body.toString());
                    String current = obj.getString("id");
                    JSONArray choices = obj.getJSONArray("answers");
                    String letters = "";
                    for (int i=0; i<choices.length(); ++i) letters += choices.getString(i);
                    if (!letters.matches("[A-H]{0,8}")) throw new IOException();
                    if (!current.equals(previous)) {
                        answer = (letters.isEmpty() ? "Bez odpovede" : letters) + "\n" + obj.getString("text");
                        until = SystemClock.elapsedRealtime() + 600000;
                        if (!previous.isEmpty()) buzz(this,letters);
                    }
                    previous = current;
                }
                state = "Pripojené";
                Thread.sleep(250);
            } catch (InterruptedException done) { return; }
            catch (Exception problem) {
                if (worker != self) return;
                state = "Obnovujem spojenie…";
                try { Thread.sleep(4000); } catch (InterruptedException done) { return; }
            } finally { if (conn != null) conn.disconnect(); }
        }
    }

    public void onTimeout(int startId,int type) { stopSelf(); }
    public void onDestroy() {
        Thread old = worker;
        worker = null;
        if (old != null) old.interrupt();
        timer.removeCallbacks(finish);
        if (wake != null && wake.isHeld()) wake.release();
        if (!state.startsWith("Neplatný")) state = "Príjem vypnutý";
        answer = "";
        getSystemService(Vibrator.class).cancel();
        super.onDestroy();
    }
}
