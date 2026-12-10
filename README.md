# ASN.1 Viewer

Ein selbsterklärender, strukturgenauer Decoder und Viewer für ASN.1-kodierte Sicherheitsstrukturen (X.509-Zertifikate, PKCS#12/PFX, CMS/PKCS#7, Sperrlisten, Zeitstempel, TSE-Exporte usw.).

> **Hinweis zur Bewerbung beim Prototype Fund (Jahrgang 03):**
> Dieser Prototyp befindet sich derzeit in aktiver Entwicklung. Das vollständige Quellcode-Repository wird daher noch nicht-öffentlich gepflegt und im Falle einer Förderzusage unter einer Open-Source-Lizenz (MIT / Apache 2.0) hier veröffentlicht.

---

## Warum ASN.1 Viewer?

Kryptografische Nachweise – von der digitalen Signatur an einer Telekom-Rechnung über elektronische Steuerbelege (TSE) bis hin zu Code-Signaturen – basieren auf der Notationssprache **ASN.1**. Bestehende Tools zeigen jedoch oft nur unübersichtliche Hex-Werte oder flache technische Tag-Bäume, die tief aufgeklappt werden müssen, um überhaupt erkennen zu können, worum es geht.

**Der ASN.1 Viewer macht komplexe PKI-Strukturen direkt lesbar:**
* **Mehrstufige Darstellung:** Umschaltbar zwischen *Technisch* (rohe TLV-Hex-Daten), *Syntaktisch* (ASN.1-Basistypen und Werte) und *Semantisch* (notationskonforme Schemata wie `Certificate`, `Validity`, `Name` kombiniert mit kontextbezogenen Kommentaren wie derzeit schon bei `-- CN=D-TRUST,…`).
* **Kontextbezogene Analyse:** Durch Eltern-Kind-Rückreferenzen im Ansichtsbaum werden auch verschachtelte Unterstrukturen (etwa innerhalb eines `BIT STRING` oder `OCTET STRING`) erkannt und verständlich benannt und kommentiert.
* **Umfangreiche OID-Datenbank:** Direkte namentliche Auflösung von Object Identifiern mit Beschreibungen, OID-Pfaden, Verweisen und Links auf zugrundeliegende Standards (RFC, ISO, ETSI, BSI etc.).
* **Lokale Sicherheit:** Im Gegensatz zu Online-Tools verlassen sensible Daten, wie etwa kryptografische Schlüssel, zur Einsichtnahme niemals den Rechner.
* **Nahtlose Windows-Integration:** Über eine Kontextmenü-Erweiterung (`ASN.1 View`) lassen sich Dateien und eingebettete Signaturen direkt aus dem Explorer heraus, sowie per Drag & Drop auch aus dem Mailprogramm laden und untersuchen.

---

## Aktueller Entwicklungsstand (Prototyp)

**Hinweis zu den Abbildungen:** Alle nachfolgenden Screenshots zeigen einen aktuellen Zwischenstand während der laufenden Prototyp-Entwicklung.

### 1. Semantische Ansicht – erster Ausbaustand (Hellmodus)
Erste Strukturerkennungen (u. a. derzeit in Teilen für X.509-Zertifikate und TSE-Transaktionslogs), Zeilenkommentare (`--`) und ausführliche OID-Metadaten machen den Inhalt bereits ohne mühsames Aufklappen verständlich:

![Semantische Ansicht eines TSE-Exports im ASN.1 Viewer](docs/images/01-semantic-view.png)

### 2. Technische Rohansicht (Hier im Dunkelmodus)
Dieselbe Datei in der technischen TLV-Hex-Ansicht – genau diese rohe Byte-Ebene zeigen herkömmliche Werkzeuge, die für Nicht-Spezialisten kaum verständlich sind:

![Technische Hex-Ansicht im Dunkelmodus](docs/images/02-technical-hex-dark.png)

### 3. Windows-Kontextmenü & PKCS#12/PFX-Entschlüsselung
Über die Explorer-Integration (im Prototyp derzeit noch als „ASN.1 Edit“ im Kontextmenü) lassen sich Dateien direkt öffnen, inklusive der Entschlüsselung geschützter Container (nach optionaler Passwort-Abfrage), wie hier `Elster.pfx` bis in die RSA-Schlüsselparameter und Zertifikate hinein:

![Windows-Kontextmenü und entschlüsselte PKCS#12-Struktur](docs/images/03-contextmenu-pfx.png)

### 4. Indefinite Length Encoding & verschachtelte Strukturen

Unterstützung von Konstrukten mit unbestimmter Länge bis zum abschließenden `End Of Contents`-Tag (`EOC`) sowie automatische Erkennung eingebetteter ASN.1-Strukturen innerhalb von `OCTET STRING`- und `BIT STRING`-Elementen:

![Indefinite Length Encoding und verschachtelte Strukturen](docs/images/04-indefinite.png)

### 5. X.680-Basistypen & erkannte Feldbezeichner

Vollständige Unterstützung der ASN.1-Basistypen nach ITU-T X.680 (u. a. `EXTERNAL`, `EMBEDDED PDV`, `CHARACTER STRING`, segmentierte Strings sowie `UTCTime` und `GeneralizedTime`) einschließlich aufgelöster Feldbezeichner (`Type name ::= Value -- Comment`). Durch die Platzierung der Nutzdaten am Hauptelement entfällt die Notwendigkeit, alle Unterelemente aufzuklappen. Hier in expandierter Darstellung:

![X.680-Basistypen und erkannte Feldbezeichner im ASN.1 Viewer](docs/images/05-x680Test.png)

---

## Einblick in den Core-Decoder (Code-Auszug)

Um die technische Architektur und Code-Qualität bereits vor der vollständigen Open-Source-Freigabe transparent zu machen, enthält dieses Repository einen Auszug aus dem Kern des ASN.1-Dekoders:

* **[`Asn.cs`](src/Asn.cs)** und Teilklasse **[`Asn.Value.cs`](src/Asn.Value.cs):** Eigenständiger, rekursiver BER/CER/DER-Decoder (`Decode()`) nach ITU-T X.680/X.690 mit Eltern-Kind-Referenzen, Unterstützung von *Indefinite Length Encoding* und Verkettung segmentierter Strings (Eigenschaft `ValueOctets`), Parsing sämtlicher 35 Universal-Typen (inklusive `REAL`, `RELATIVE-OID` und ISO-8601-Zeitformaten (`UTCTime`, `GeneralizedTime`, `DATE`, `TIME-OF-DAY`, `DATE-TIME`, `DURATION`), transaktionaler Validierung verschachtelter In-Band-Strukturen, sowie strukturierter Typ- und Wertaufbereitung (`Type`, `Value`). Weitergehende Details wie Bezeichner (`name ::=`) und Kommentare (`-- …`) werden erst in einer partiellen Asn-Klasse durch die Recognizer-Factory aufgefüllt.

* **[`Extensions.cs`](src/Extensions.cs):** Performante Hilfsmethoden für speichereffiziente Byte- und String-Verarbeitung (`ReadOnlySpan<byte>`, `ReadOnlyMemory<byte>`, `string.Create`, `FrozenSet`, `StringBuilder`), stackbasiertes TreeView-Handling, Kontext-Menü und Farbraum-Berechnungen für den Dunkelmodus.

> **Urheberrecht:** Copyright © 2026 Peter-Michael Hager. Alle Rechte vorbehalten. Bereitgestellt zur technischen Begutachtung im Rahmen der Bewerbung beim Prototype Fund.

#### Was bereits läuft:
- [x] Rekursiver ASN.1-Dekoder (C#) mit Eltern-Kind-Referenzen und Unterstützung von indefiniten Längen sowie sehr großen Dateien
- [x] Technische Rohansicht (`Technical`) sowie erster Ausbaustand der semantischen Ansicht (`Semantic`)
- [x] Farblich differenzierte Baumansicht mit Hell-, System- und Dunkelmodus
- [x] Umfangreiche OID-Auflösung über eine extern erweiterbare JSON-Datenbank mit Anmerkungen und Links zu Normen-Standards im Detail-Panel
- [x] Windows-Kontextmenü-DLL (C++) für eigenständige ASN.1-Dateien, Container (PEM, TAR), Binärdateien und (noch experimentell) signierten E-Mails und PDFs

---

## Geplante Weiterentwicklung (Förderzeitraum)

Im Rahmen der Prototype-Fund-Förderung soll der Prototyp zu einem vollständigen Werkzeug ausgebaut werden:

- [ ] **Vervollständigung des syntaktischen Modus (`Syntactic`):** Ausbau der eigenständigen UI-Ansicht für die rein syntaktische Darstellung (inklusive expliziter Struktur- und erforderlicher Längenangaben,  impliziter/expliziter Context-Tags sowie verzögerungsfreiem In-Place-Moduswechsel)
- [ ] **Ausbau des semantischen Modus (`Semantic`):** Anpassung an den Notations-Standard sowie Orientierungshilfen durch farbliche Zuordnung syntaktischer und semantischer Regeln
- [ ] **Vervollständigung der Recognizer-Engine:** Erweiterung der Struktur-Recognizer sowie Aufbau einer umfassenden Schema-Datenbank (in Zusammenarbeit mit [CeHase/ASN1Viewer](https://github.com/CeHase/ASN1Viewer)) für notationskonforme Darstellung und individualisierte Zeilenkommentare (`-- …`) aller gängigen X.509-, PKCS-, CMS-, eIDAS- und BSI-Standards sowie ihrer Unterelemente
- [ ] **Vertrauensstellung:** Visuelle Kenntlichmachung der Prüfung gefundener Zertifikatsketten und ihres Typs (Root/Sub/End)
- [ ] **Synchronisierte Hex-/Byte-Ansicht:** Direktes Nachvollziehen von Offsets und Längen im Rohdatenstrom
- [ ] **Erweiterte Dokumenten- & Container-Analyse:** Vertiefte Auswertung komplexer PDF-Signaturen und verschachtelter E-Mail-Anhänge, sowie Ausbau der Drag & Drop-Funktionalität
- [ ] **Mehrsprachigkeit & Kontext-Hilfe:** Deutsche und englische Oberfläche sowie direkte Verweise auf Referenz-Standards
- [ ] **Plattform-Portabilität (Linux):** Nutzung des plattformunabhängigen .NET-Kerns als Basis für eine spätere Linux-Unterstützung

---


### *Informativ:* Anwendungsgebiete in denen ASN.1 zum Einsatz kommt

ASN.1 wird zur Definition einer Vielzahl von Protokollen verwendet. Die wichtigsten Anwendungsgebiete sind Kryptographie, Telekommunikation und Biometrie. Hier eine Auswahl:

**1. Public-Key-Infrastruktur (PKI) & X.509-Ökosystem**

Das mit Abstand häufigste Einsatzgebiet in der Praxis (TLS, S/MIME, Code Signing, eIDAS).

| **Protokoll / Standard**                          | **Typische Dateiendungen** | **Einstiegsstruktur & Erkennungsmerkmal**                    |
| ------------------------------------------------- | -------------------------- | ------------------------------------------------------------ |
| **X.509 Zertifikate** *(RFC 5280)*                | .cer, .crt, .der, .pem     | Certificate  ::= SEQUENCE (tbsCertificate, signatureAlgorithm, signatureValue),  Version (0, 1, 2) |
| **X.509 CRL** *(Sperrlisten, RFC 5280)*           | .crl                       | CertificateList  ::= SEQUENCE (tbsCertList, signatureAlgorithm, signatureValue) |
| **PKCS#10 (CSR)** *(Zertifikatsantrag, RFC 2986)* | .csr, .req, .p10           | CertificationRequest  ::= SEQUENCE (certificationRequestInfo,  signatureAlgorithm, signature) |
| **OCSP** *(Online-Statusprüfung, RFC 6960)*       | .ors, HTTP-Body            | OCSPRequest  / OCSPResponse (ENUMERATED responseStatus + EXPLICIT ResponseBytes mit OID 1.3.6.1.5.5.7.48.1.1) |
| **RFC 3161 Zeitstempel** *(TSP)*                  | .tsq, .tsr                 | TimeStampReq  / TimeStampResp (PKIStatusInfo + CMS ContentInfo mit eContentType 1.2.840.113549.1.9.16.1.4  TSTInfo) |


**2. Kryptografische Container & Schlüsselformate (PKCS / CMS)**

Umschläge für Signaturen, Verschlüsselung, private Schlüssel und Zertifikatsspeicher.

| **Protokoll / Standard**                 | **Typische Dateiendungen** | **Einstiegsstruktur & Erkennungsmerkmal**                    |
| ---------------------------------------- | -------------------------- | ------------------------------------------------------------ |
| **PKCS#7 / CMS** *(RFC 5652)*            | .p7b, .p7c, .p7m, .p7s     | ContentInfo  ::= SEQUENCE (contentType OID 1.2.840.113549.1.7.* +  EXPLICIT content) |
| **PKCS#8** *(Private Keys, RFC 5958)*    | .key, .pk8, .p8            | PrivateKeyInfo  ::= SEQUENCE (Version, AlgorithmIdentifier, OCTET STRING) oder  EncryptedPrivateKeyInfo |
| **PKCS#1** *(RSA-Schlüssel, RFC 8017)*   | .pem, .der                 | RSAPublicKey (2 INTEGER) oder RSAPrivateKey (9 INTEGER) |
| **SEC 1 / RFC 5915** *(EC-Schlüssel)*    | .pem, .der                 | ECPrivateKey  ::= SEQUENCE (INTEGER 1, OCTET STRING privateKey, optional curve OID,  publicKey) |
| **PKCS#12 / PFX** *(Keystore, RFC 7292)* | .pfx, .p12                 | PFX ::=  SEQUENCE (INTEGER 3, authSafe als CMS ContentInfo, optional macData) |


**3. Elektronische Signaturen, Smartcards & Behördenstandards (Europa / Deutschland)**

Besonders relevant im europäischen Rechtsraum (eIDAS) und im deutschen Gesundheits-/Behördenumfeld.

| **Protokoll / Standard**                                     | **Typische Dateiendungen** | **Einstiegsstruktur & Erkennungsmerkmal**                    |
| ------------------------------------------------------------ | -------------------------- | ------------------------------------------------------------ |
| **CAdES** *(ETSI EN 319 122)*                                | .p7m, .p7s, .asic          | CMS SignedData mit speziellen signedAttrs-OIDs (1.2.840.113549.1.9.16.2.*) |
| **PKCS#15 / ISO 7816-15** *(Smartcard-Dateisystem)*          | Smartcard-Dumps            | Strukturen wie PKCS15Objects ([Context 0..7]) für Objekte, PINs und Schlüssel auf Chipkarten |
| **eIDAS / QES-Erweiterungen** *(ETSI EN 319 412)*            | Teil von X.509             | qcStatements-Extension (1.3.6.1.5.5.7.1.3) mit OIDs unter  0.4.0.1862.1.* |


**4. Netzwerk-, Authentifizierungs- & Verzeichnisprotokolle**

Diese Protokolle verwenden auch `Application` Tags.

| **Protokoll / Standard**                      | **Typische Dateiendungen**    | **Einstiegsstruktur & Erkennungsmerkmal**                    |
| --------------------------------------------- | ----------------------------- | ------------------------------------------------------------ |
| **Kerberos v5 & GSS-API** *(RFC 4120 / 2743)* | Netzwerk-Mitschnitte, .keytab | Nutzt **Application-Tags**  ([APPLICATION 10] AS-REQ, [APPLICATION 11] AS-REP, [APPLICATION 14] AP-REQ,  [APPLICATION 0] InitialContextToken)
| **LDAP** *(RFC 4511)*                         | PCAP / Netzwerk-Dumps         | LDAPMessage  ::= SEQUENCE (messageID INTEGER, protocolOp CHOICE mit [APPLICATION 0..25]) |
| **SNMP  v1 / v2c / v3** *(RFC  3416)*         | PCAP / Netzwerk-Dumps         | Message  ::= SEQUENCE (version INTEGER, community OCTET STRING, data CHOICE mit  [Context 0..8]) |


**5. Telekommunikation, IoT & Automotive (ein Ausblick)**

- **3GPP / Mobilfunk (LTE / 5G RRC, S1AP, NGAP):** Nutzt zumeist **PER** (*Packed Encoding Rules* – bit-gepackt, ohne Tags/Längen) statt BER/DER.
- **Automotive (V2X / C-ITS, IEEE 1609.2 / ETSI TS 103 097):** Nutzt **OER / COER**  (*Octet Encoding Rules*) für Fahrzeug-zu-Fahrzeug-Zertifikate.

---

### Team & Hintergrund

Entwickelt von **Peter-Michael Hager** – Langjährige Erfahrung in der Entwicklung von ASN.1- und PKI-Software (u. a. GERVA für DATEV, nPA, ePass, diverse SmartCards, Dyalog Cryptographic Library, Entwicklung und Entwickler-Support für Technische Sicherheitseinrichtungen / TSE).

**Mitwirkung (ASN.1-Definitionen & Schemata):** **Cecile Hesse** – Aufbereitung und Pflege der standardisierten ASN.1-Moduldefinitionen (siehe [CeHase/ASN1Viewer](https://github.com/CeHase/ASN1Viewer)).
