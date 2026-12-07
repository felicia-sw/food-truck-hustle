Food Truck Hustle — Panduan Menjalankan Build macOS (.app)
==========================================================

Jika file FoodTruckHustle.app diunduh lewat Google Drive / USB dari Windows,
macOS Gatekeeper dapat memunculkan peringatan "App is damaged and can't be opened"
karena izin eksekusi UNIX terhapus di sistem file Windows.

Jalankan dua perintah berikut di Terminal (pada folder tempat FoodTruckHustle.app berada):

    chmod -R +x FoodTruckHustle.app/Contents/MacOS/
    xattr -cr FoodTruckHustle.app

Setelah itu, klik dua kali FoodTruckHustle.app untuk memainkan game.
