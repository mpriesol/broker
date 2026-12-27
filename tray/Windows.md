# Service Broker 1.3 pre Windows x64

Ukonči starý Service Broker cez menu pri hodinách. Rozbaľ ZIP do samostatného priečinka a spusti Windows/Service Broker.exe. Súbor settings.json nechaj vedľa EXE. Windows si môže ikonu zaradiť do ponuky pod šípkou pri hodinách.

- Ctrl+Alt+B zobrazí alebo skryje ikonu pri pozastavení. Prvé spustenie je pozastavené a v priloženej konfigurácii je ikona skrytá.
- Ctrl+Alt+S zapne medzerník bez potvrdzovania. Ak chýbajú kľúče, najprv ich zadaj. Opakovaným stlačením snímanie pozastavíš. Ikona zostane počas snímania aj spracovania dostupná a jej vzhľad sa nemení. Keď na ňu presunieš myš, zobrazí sa stav Pozastavené, Aktívne alebo Spracúvam.
- Medzerník pri aktívnom snímaní odošle snímku všetkých monitorov do plateného API OpenAI. Počas spracovania sa ďalšie stlačenia ignorujú. Pozastavenie nezruší rozbehnuté odoslanie. Pred písaním pozastav snímanie.
- V settings.json zmeň hodnoty TrayHotkey a CaptureToggleHotkey. Použi Ctrl, Alt alebo Shift v kombinácii s jedným písmenom A až Z alebo číslicou 0 až 9. Vyber dve rôzne skratky. HideTrayWhenPaused určuje počiatočné skrytie ikony. Zmeny sa načítajú po ukončení a opätovnom spustení.

Pravým tlačidlom na ikone otvor Prístupové kľúče. Zadaj vlastný kľúč z https://platform.openai.com/api-keys a hodnotu WRITE_TOKEN z /opt/broker/hub/.env. Kľúče sa neukladajú do settings.json. Klient podporuje aj premenné prostredia OPENAI_API_KEY a BROKER_WRITE_TOKEN. Fakturácia API je samostatná. Predvolený model je gpt-5.4-mini. Pre náročnejšie zadania môžeš nastaviť gpt-5.4 v poli Model.

EXE nie je digitálne podpísané. Používaj iba obsah, ktorý smieš zdieľať. Over výsledky AI.
