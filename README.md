# Service Broker

Samostatný prijímač na https://hub.biketrek.sk/broker. Caddy posiela na kontajner iba /broker a /broker/*. Ostatné cesty vrátane /api zostávajú v Inventory Hube. Broker nepotrebuje jeho databázu ani účet. Má samostatné prístupové kódy pre jednu súkromnú dvojicu odosielateľ a prijímač. Každý človek s kódom na čítanie vidí posledný výsledok.

## Nasadenie na server s Docker Compose

Spusti na serveri, kde beží Caddy. Pri použití ZIP rozbaľ priečinok hub mimo webového koreňa. Pri použití Git po publikovaní stačí `git clone https://github.com/mpriesol/broker.git` a `cd broker`. V oboch prípadoch musíš vidieť priečinok hub.

1. Zisti názov kontajnera s Caddy a jeho siete. Namiesto NAZOV dosaď skutočný názov.

```bash
docker ps --format '{{.Names}}  {{.Image}}'
CADDY=NAZOV
docker inspect "$CADDY" --format '{{range $name, $_ := .NetworkSettings.Networks}}{{println $name}}{{end}}'
docker inspect "$CADDY" --format '{{range .Mounts}}{{println .Source " -> " .Destination}}{{end}}'
```

2. Ak je v zozname inventory-hub-net, spusti nasledovný príkaz. Pri inej sieti zadaj jej názov pri prvom spustení cez `CADDY_NETWORK=nazov bash hub/start.sh`. Zvoľ sieť zdieľanú s Caddy. Netreba otvárať port na hostiteľovi.

```bash
bash hub/start.sh
```

Skript pri prvom štarte vytvorí súkromný súbor hub/.env s dvoma náhodnými kódmi a spustí samostatný Compose projekt service-broker. Počkaj na Service Broker OK. Kódy si prečítaj lokálne na serveri v súbore hub/.env. Nedávaj ho do Gitu ani do správ. Kódy platia do výmeny v .env a opätovného spustenia skriptu. Pri aktualizácii zachovaj tento súbor.

3. V hostiteľskom súbore pripojenom do /etc/caddy/Caddyfile zálohuj pôvodný obsah. Vnútri existujúceho bloku hub.biketrek.sk vlož pred handle_path /api/* a pred všeobecný handle presne obsah hub/Caddy.snippet.

```caddyfile
  @service_broker path /broker /broker/*
  handle @service_broker {
    reverse_proxy service-broker:8080 {
      header_up -Cookie
      header_down -Set-Cookie
    }
  }
```

Ponechaj pôvodné smerovanie vrátane API, SPS a webu. Nepouži handle_path pre Broker, lebo server očakáva celú cestu. Ak je pripojený iba jeden súbor, úprava cez premenovanie môže nechať v kontajneri pôvodný obsah. Over, či kontajner zmenu vidí. Zmenu uchovaj aj v trvalej správe konfigurácie servera.

```bash
docker exec "$CADDY" grep service-broker /etc/caddy/Caddyfile &&
docker exec "$CADDY" caddy validate --config /etc/caddy/Caddyfile &&
docker exec "$CADDY" caddy reload --config /etc/caddy/Caddyfile
curl -fsS https://hub.biketrek.sk/broker | grep 'Service Broker'
curl -sS -o /dev/null -w '%{http_code}\n' https://hub.biketrek.sk/broker/result
```

Posledný príkaz má bez kódu vrátiť 401. Pri 502 skontroluj spoločnú sieť a `docker compose -p service-broker -f hub/compose.yaml logs --tail 30`. Pri zobrazení Inventory Hubu skontroluj načítanie nového Caddyfile. Pre návrat odstráň vložený blok, over a znovu načítaj Caddy, potom z priečinka hub spusti `docker compose -p service-broker down`.

## Windows x64

Rozbaľ celý priečinok Windows. Ponechaj settings.json vedľa Service Broker.exe. Súbor EXE je nepodpísaný. Spusti ho a v menu ikony pri hodinách vyber Prístupové kľúče. Zadaj OpenAI API kľúč s kreditom a hodnotu WRITE_TOKEN. Kľúče sa neukladajú na disk. Alternatívou sú premenné prostredia OPENAI_API_KEY a BROKER_WRITE_TOKEN.

Po voľbe Zapnúť medzerník aplikácia pri stlačení samotného medzerníka odosiela snímku všetkých monitorov do plateného OpenAI Responses API so store=false. Používaj iba obsah, ktorý smieš zdieľať a spracovať. Najprv skry citlivé údaje vrátane kódov. Aktívna skratka bráni bežnému písaniu medzier. Počas spracovania sa ďalšie stlačenia ignorujú. Pozastavenie nezruší rozbehnutú požiadavku.

## Mobil

- Na webe /broker vlož READ_TOKEN. Pri aktívnom prehliadači môžeš otestovať alebo zopakovať vzor. Chrome potrebuje otvorenú stránku v popredí.
- Pre zamknutú obrazovku použi priložené APK pre Android 8 a novší. Povoľ oznámenia, vlož READ_TOKEN, spusti príjem a počkaj na stav Pripojené. Potom zamkni displej. Prehliadač môžeš zavrieť. Výsledok si prečítaš v aplikácii po odomknutí. Prvé načítanie existujúceho výsledku nevibruje. Príjem zastavíš v aplikácii alebo oznámení.
- READ_TOKEN platí až do výmeny na serveri. Od verzie 1.1 aplikácia príjem sama časovo neobmedzuje. Pri aktívnom príjme udržiava procesor v bdelom stave, čo zvyšuje spotrebu batérie. Po použití zastav príjem. Android 15 a novší môže ukončiť službu dataSync po šiestich hodinách na pozadí v rámci 24 hodín. Režim Nerušiť, obmedzenia batérie, Doze a výpadky siete môžu oneskoriť alebo potlačiť doručenie. V prípade potreby povoľ neobmedzenú batériu pre túto aplikáciu. Po reštarte telefónu spusti príjem znova.
- A až H zodpovedajú jednému až ôsmim impulzom. Skupiny delí 1,1 sekundy. Skús otázku „Vyber párne čísla. A) 2 B) 3 C) 4“. Očakávaj jeden a potom tri impulzy. Neistá odpoveď nevibruje. AI sa môže mýliť.
- Server má iba posledný výsledok na 10 minút v pamäti. Pri výpadku alebo rýchlom slede výsledkov sa môžu predošlé preskočiť. Hub nedostáva obrázok ani kľúč OpenAI. Text môže obsahovať znenie otázky. Kódy neposielaj v URL a nezapínaj logovanie autorizačných hlavičiek.

## Zostavenie a testy

Windows vyžaduje .NET 8 SDK. V tray spusti `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ../out/Windows` a skopíruj settings.json vedľa EXE.

Android využíva Java 21, ECJ 3.39, Android SDK Platform 35 a Build Tools 35. V android spusti `bash build.sh` s premennými TOOLS (adresár Build Tools), PLATFORM (android.jar), ECJ (ecj.jar), KEYSTORE (vlastný podpisový súbor s jedným kľúčom), STOREPASS (heslo). Kľúč uchovaj súkromne. Pre iný podpis treba pred inštaláciou odinštalovať staré APK.

Pre test v hub spusti `node test.cjs` s dostupným balíkom playwright a Chromiom (premenná CHROME). Test používa lokálny server na porte 18187 a simulované vibrácie.
