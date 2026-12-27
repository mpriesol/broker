package sk.biketrek.broker;

import android.app.Activity;
import android.content.Intent;
import android.os.*;
import android.text.InputType;
import android.view.*;
import android.widget.*;

public class Main extends Activity {
    private final Handler ui = new Handler(Looper.getMainLooper());
    private TextView status, result;
    private LinearLayout panel;
    private final Runnable refresh = new Runnable() {
        public void run() {
            status.setText(Receiver.state);
            result.setText(SystemClock.elapsedRealtime() < Receiver.until ? Receiver.answer : "");
            ui.postDelayed(this, 750);
        }
    };
    private TextView text(String value, int size) {
        TextView t = new TextView(this);
        t.setText(value);
        t.setTextSize(size);
        t.setTextColor(0xff13483f);
        t.setPadding(0,20,0,20);
        panel.addView(t);
        return t;
    }
    private void button(String value, View.OnClickListener listener) {
        Button b = new Button(this);
        b.setText(value);
        b.setOnClickListener(listener);
        panel.addView(b);
    }
    public void onCreate(Bundle saved) {
        super.onCreate(saved);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
        ScrollView scroll = new ScrollView(this);
        panel = new LinearLayout(this);
        panel.setOrientation(LinearLayout.VERTICAL);
        panel.setPadding(44,100,44,100);
        panel.setBackgroundColor(0xffeff5f1);
        scroll.addView(panel);
        setContentView(scroll);
        text("Service Broker",28);
        status = text("",17);
        result = text("",20);
        text("Zadaj READ_TOKEN. Po pripojení môžeš zamknúť displej. Príjem môžeš zastaviť v oznámení. Počas príjmu sa zvyšuje spotreba batérie.",16);
        EditText key = new EditText(this);
        key.setHint("Kód na čítanie");
        key.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_PASSWORD);
        key.setSaveEnabled(false);
        panel.addView(key);
        button("Spustiť príjem", v -> {
            String token = key.getText().toString().trim();
            if (!token.matches("[A-Za-z0-9_-]{32,128}")) {
                key.setError("Skontroluj kód na čítanie");
                return;
            }
            try {
                startForegroundService(new Intent(this,Receiver.class).putExtra("key",token));
                key.setText("");
            } catch (RuntimeException e) {
                Toast.makeText(this,"Android nepovolil príjem. Skontroluj limit služieb.",Toast.LENGTH_LONG).show();
            }
        });
        button("Test A + C", v -> Receiver.buzz(this,"AC"));
        button("Zastaviť príjem", v -> stopService(new Intent(this,Receiver.class)));
        text("A = jeden impulz, B = dva, C = tri. Dlhšia pauza oddeľuje možnosti. Výsledok AI môže byť nesprávny.",15);
        if (Build.VERSION.SDK_INT >= 33 && checkSelfPermission("android.permission.POST_NOTIFICATIONS") != 0)
            requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},1);
    }
    protected void onResume() { super.onResume(); ui.post(refresh); }
    protected void onPause() { ui.removeCallbacks(refresh); super.onPause(); }
}
