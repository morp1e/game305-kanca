# John sprite soketleri

`Assets/_Project/Art/Characters/John/sockets.json`, John sprite sayfasındaki 41 karenin `shoulder`, `hook_hand` ve `sword_grip` noktalarını tutar. Koordinatlar 64×64 kare içinde sol üstten başlar ve piksel merkezini gösterir. Renk ve opaklık denetimi kaynak PNG üzerinden yapılır.

`Tools/Necrosword/Content/John Soketlerini Aktar ve Prefaba Bağla` menüsü JSON'u `JohnSpriteSockets.asset` ScriptableObject'ine aktarır, kaydeder ve `Player.prefab` üzerindeki rig ile animasyon sürücüsüne bağlar. Nokta dönüşümü sprite pivotu ve PPU değerini kullanır; böylece `Visual` altındaki y=-0.9 konumu ve sprite flip'i dünya konumuna dahil olur.

`PlayerArmRig.ShoulderAimSocket` omuz yön transform'udur. `HookHandTip` ve `SwordHandTip` kare değiştikçe `hook_hand` ve `sword_grip` konumlarına taşınır. Yeni çizimlerde soket verisini PNG üzerinde ölçüp JSON'u güncelleyin, sonra aktarım menüsünü çalıştırın.
