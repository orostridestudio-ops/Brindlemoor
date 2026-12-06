# Quái mới theo khu

Mục tiêu: dơi, nhện, rắn thường chỉ còn ở Mossroot (khu cơ bản). Mỗi khu khác thay chúng bằng con của riêng khu,
**thay chứ không bỏ**: con mới nhận đúng tỉ lệ xuất hiện (weight) của con bị thay, nên số quái mỗi khu giữ như cũ.
Con đặc biệt (dơi băng Frostdeep...) giữ nguyên. Hình con mới vẽ nháp cho duyệt trước rồi mới đưa vào game.
Mỗi con có kịch bản chứng minh né được và đánh được.
**Không có sát thương do chạm/quệt:** chỉ đòn đánh rõ ràng, có báo trước (lao xuống, cắn có lấy đà, bắn...) mới làm mất máu.

Duyệt từng con một. Trạng thái: **đã duyệt** / chờ duyệt. Con 1-6 **đã làm** (04/12): code Scripts/Enemies (Leech, FlyingSquirrel, Hedgehog, StingerBee, HiveBeetle, Kobold), hình ArtGenerator.Critters, kịch bản "new creature ...".

---

## 1. Đỉa treo — Drowned Grotto — **đã duyệt, đã làm** (04/12)

Thay: dơi (2) + nhện (1) treo trần của Grotto → đỉa treo weight 3.

- **Hình:** đỉa xanh rêu đen, bóng nhớt, dài ~nửa ô; treo lủng lẳng dưới trần túi khí, lắc nhẹ như sợi rong.
  Bám vào người thì co tròn, phồng đỏ dần. Dạng no: tròn căng, đỏ sẫm, nằm im.
- **Treo:** yên dưới trần. Người chơi vào cột ngay dưới (~1 ô rộng) thì rung 0,4 s báo trước rồi rơi thẳng xuống
  (bước sang bên là tránh).
- **Rơi trúng đầu:** mất 1 máu ngay và đỉa dính vào người. Dính đủ 5 s thì mất thêm 1 máu nữa, rồi tự rơi ra,
  chuyển sang **dạng no**: chỉ nằm im, không làm gì nữa.
- **Gỡ sớm (trước 5 s, khỏi mất máu thứ hai):** lặn hẳn xuống nước 1 s, hoặc nhảy liền 3 lần, hoặc bị một đòn bất kỳ
  trúng người.
- **Rơi hụt:** chạm đất rồi **bò đi tuần dưới sàn** (qua lại giữa hai mép/tường), không leo lại lên trần nữa.
  Bò ngang qua người chơi thì không gây gì (không có sát thương do chạm), nhưng nó vẫn nguy hiểm:
- **Bật cắn (khi đang bò):** người chơi ở cùng hàng, trong ~3 ô phía trước, thì nó co mình lại 0,4 s (báo trước) rồi
  bật vọt về phía người chơi một đường thấp. Trúng thì như rơi trúng đầu: mất 1 máu, dính vào người (5 s mất thêm 1,
  rồi rơi ra nằm im dạng no; gỡ sớm bằng lặn / nhảy 3 lần / trúng đòn). Hụt (người nhảy qua hay lùi ra) thì đáp
  xuống, nằm giãy 1 s (chém dễ) rồi bò tuần tiếp; nghỉ ~1,5 s mới bật được lần nữa.
- **Máu:** 1 — một nhát roi/kiếm, hay ném đá trúng (kể cả lúc đang treo) là chết.
- **Hợp khu:** canh đúng các túi khí người chơi phải ngoi lên thở; cách gỡ tự nhiên nhất là lặn — dùng cơ chế của khu.
- **Kịch bản:** đứng cạnh thì rơi hụt rồi bò tuần; bò qua người không mất máu; co mình rồi bật cắn trúng thì dính,
  nhảy qua thì hụt; rơi trúng mất 1 máu; dính 5 s mất thêm 1 rồi rơi ra nằm im (no);
  lặn 1 s / nhảy 3 lần gỡ được trước 5 s; một nhát là chết.

---

## 2. Sóc bay — Briarwood Canopy — **đã duyệt, đã làm** (04/12)

Thay: nhện (1) + dơi (0,5) treo trần của Briarwood → sóc bay weight 1,5.

- **Hình:** sóc nâu đỏ, bụng kem, đuôi xù to, lớp da nối chân trước - chân sau. Bám: treo ngược dưới trần/cành,
  đuôi rủ. Lượn: dang da thành hình vuông như cánh diều. Dưới đất: chạy bốn chân, đuôi dựng.
- **Lượn (một lần duy nhất):** người chơi phía dưới chéo, cách 3-7 ô ngang, thì rít 0,5 s báo trước rồi lao theo
  một đường chéo thẳng nhắm chỗ người chơi đứng lúc rít; không đổi hướng giữa chừng (chạy tiếp / nhảy là né).
  Đâm trúng: mất 1 máu. Trần hoặc cành chắn đường chéo thì không lượn.
- **Sau cú lượn (trúng hay hụt):** đáp đất và **ở lại dưới đất**, không leo lên lượn lại. Từ đó là quái đất, cắn
  **như con rắn**: đi tuần qua lại (quay đầu ở tường/mép), người chơi tới gần thì ngả người lấy đà (~0,35 s,
  kêu chí chí) rồi chồm cắn; chỉ cú chồm mới mất máu (1), chạm/quệt không sao; cắn xong nghỉ ~0,9 s.
- **Máu:** 1 — một nhát là chết, kể cả lúc đang lượn.
- **Hợp khu:** tán rừng nhiều cành và khoảng cao; phải để mắt cả phía trên chéo hai bên.
- **Kịch bản:** rít báo trước rồi mới lượn; chạy tiếp thì lượn hụt; sau khi đáp nó ở dưới đất (không leo lại);
  đi xuyên qua không mất máu; lấy đà rồi chồm cắn trúng mất 1, lùi ra thì hụt; một nhát là chết.

---

## 3. Nhím rừng — Briarwood Canopy — **đã duyệt, đã làm** (04/12)

Thay: rắn (0,5) của Briarwood → nhím rừng weight 0,5. (Tắc kè hoa bỏ: trùng leaflurk đã có.)

- **Hình:** nhím nâu đất, lưng gai sọc kem, mõm nhọn, chân ngắn; xù lên thì lưng thành quả cầu gai.
- **Đi tuần:** lạch bạch qua lại, quay đầu ở tường/mép; đi ngang qua người chơi không gây gì.
- **Xù gai bắn (đòn duy nhất):** người chơi trong ~3 ô cùng tầng thì dừng, khom xù gai 0,5 s (gai rung, "xì"),
  rồi bắn 3 gai hình quạt về phía người chơi (1 ngang, 2 chếch lên), bay ~5 ô, trúng mất 1 máu. Cúi né gai ngang;
  nhảy qua hay lùi xa né cả loạt. Bắn xong nghỉ ~2 s.
- **Lúc đang xù:** đòn từ phía trước bật ra (không ăn); sau khi bắn xẹp gai đứng thở 1 s (dễ chém); đánh từ sau
  lưng hay bom thì lúc nào cũng ăn.
- **Máu:** 2 nhát. **Chỉ chém hoặc bắn/ném mới giết được.** Giẫm lên đầu nó: **người chơi mất 1 máu** (lưng
  toàn gai - ngoại lệ có chủ ý của quy tắc "không sát thương do chạm", người chơi tự nhảy vào gai); **không bị bật ra**.
- **Hợp khu:** rừng gai; là quái bắn tầm xa dưới đất duy nhất của khu (khác leaflurk lưỡi gần, khỉ, sóc bay).
- **Kịch bản:** luôn có 0,5 s xù gai trước khi bắn; cúi né gai ngang; xa ≥5 ô không trúng; xù gai thì chém trước
  bị bật; sau khi bắn 2 nhát là chết; đi ngang qua không mất máu; giẫm lên đầu mất 1 máu (không bị bật ra), nhím không sao.

---

## 4. Ong xạ thủ — Waxhive — **đã duyệt, đã làm** (04/12, ý của người dùng)

Thay: dơi (1) + nhện (1) treo trần của Waxhive → ong xạ thủ weight 2. (Tổ ong vò vẽ và chim ăn ong bỏ.)

- **Hình:** ong thân dài, bụng sọc cam-nâu thon nhọn, kim to lộ ra ở đuôi; khi mệt thì cánh rủ, ngồi bệt dưới đất.
- **Bay:** lơ lửng ở khoảng cách 4-6 ô quanh người chơi, giữ tầm, không lao vào người.
- **Bắn kim từ đuôi (đòn duy nhất):** chổng đuôi nhắm người chơi, bụng phát sáng/rung 0,5 s (báo trước), rồi bắn
  một kim thẳng theo hướng đã nhắm lúc báo (không đuổi theo). Trúng mất 1 máu. Bắn **2 phát** (cách nhau ~1 s,
  mỗi phát có báo trước riêng).
- **Mệt:** bắn xong 2 phát thì hạ cánh xuống đất ngồi thở ~2 s (không đánh, dễ chém), rồi bay lên lại và lặp lại.
- **Máu:** 1 — một nhát / một phát ném là chết, kể cả đang bay.
- **Không sát thương do chạm.**
- **Hợp khu:** khác ong thợ (lao ngang), ong lính (đâm thẳng xuống): đây là ong bắn tầm xa, có nhịp nghỉ rõ ràng.
- **Kịch bản:** luôn có 0,5 s báo trước mỗi phát; bước khỏi đường kim thì hụt; đúng 2 phát rồi hạ cánh ~2 s;
  chém lúc nó ngồi là chết; sau đó bay lên bắn tiếp; chạm vào không mất máu.

---

## 5. Bọ tổ — Waxhive — **đã duyệt, đã làm** (04/12)

Thay: nhện (0,4) đi dưới đất của Waxhive → bọ tổ weight 0,4. (Bọ sáp bỏ: vệt sáp trùng vũng mật của Full Comb.)

- **Sửa 04/12:** chuyển xuống **dưới đất** (ở vách mật người đang leo không chém được nó); giữ hình đầu tiên.
- **Hình:** bọ cánh cứng nhỏ nâu đen bóng, hai càng kẹp to, ló râu ra khỏi lỗ; nấp dưới **sàn sáp**.
- **Ẩn:** vùi trong sàn, râu ngọ nguậy là dấu hiệu; đứng cạnh nó không sao.
- **Cắn (đòn duy nhất):** người chơi **dẫm lên** nó thì nó trồi lên giơ càng 0,5 s (báo trước) rồi cắn, không quay
  đầu. Trúng: mất 1 máu. Né: bước ra khỏi nó.
- **Sau khi cắn:** nằm ngoài thở 1,5 s - lúc này 1 nhát chém là chết - rồi chui lại xuống sàn.
- **Số lượng (sửa 04/12):** ngoài phần thay nhện trong bảng quái còn thêm con vùi sẵn dưới sàn (`hiveBeetleChance`), khoảng 3-4 con một màn; quái khác giữ nguyên số.
- **Máu:** 1 — chém được lúc ra ngoài; lúc ẩn chỉ bom tới.
- **Không sát thương do chạm.**
- **Kịch bản:** đứng cạnh không sao; dẫm lên thì 0,5 s giơ càng rồi cắn mất 1; bước ra thì né; ra ngoài thì 1 nhát chết.

---

## 6. Yêu tinh mỏ — Emberdeep Mines — **đã duyệt, đã làm** (04/12)

Thay: dơi (1) treo trần của Emberdeep → yêu tinh mỏ weight 1. (Dơi lửa để dành cho khu dung nham; giun khoan bỏ.)

- **Hình:** yêu tinh nhỏ (~nửa người chơi), da xám tro, tai nhọn dài, mắt vàng sáng; đội đèn mỏ cũ quá cỡ, đeo
  túi vải đầy quặng; bám ngược dưới xà/gờ trần.
- **Bám trần:** đu dọc trần theo người chơi, giữ khoảng cách 3-6 ô; đèn lắc lư là dấu hiệu trong tối.
- **Ném quặng (đòn duy nhất):** giơ tay quá đầu 0,5 s (báo trước) rồi ném vòng cung tới chỗ người chơi đứng lúc
  giơ tay; trúng mất 1 máu; chạy tiếp / lùi là né. Nghỉ ~1,5 s giữa hai lần ném.
- **Quặng hụt:** vỡ tan trên sàn, không để lại gì (sửa 04/12).
- **Hết quặng:** túi 3 cục; hết thì chạy dọc trần tới vách đất đào lấy thêm (~2 s, lạch cạch, đứng yên - dễ đánh).
- **Máu:** 1 — một nhát chém hay một cục ném trúng; bị đánh rơi khỏi trần là chết.
- **Không sát thương do chạm.**
- **Kịch bản:** luôn có 0,5 s giơ tay; chạy tiếp thì né; quặng hụt vỡ, không để lại gì; 3 cục rồi đi
  đào; chạm không mất máu.

---

## 7. Dơi máy — Gearworks — **đã duyệt, đã làm** (04/12, ý của bạn)

Thay: dơi (1) treo trần của Gearworks → dơi máy weight 1 (drone 2 giữ nguyên).

- **Hình:** dơi thân đồng thau, cánh là tấm sắt trên khung đồng, chìa vặn dây cót sau lưng, mắt đèn đỏ.
- **Đánh:** y như dơi thường (ngủ trên trần, thấy thì bay tới, lùi lại một nhịp rồi lao; chỉ cú lao mất 1).
- **Chết:** rơi thành xác máy tích tắc, nháy mắt, toé lửa 2 s rồi nổ như bom (bán kính 1,6; người đứng gần mất 2).
  Xác là bom đang cháy ngòi: nhặt ném được, nổ dây chuyền được, bọ ăn sắt nuốt được.
- **Kịch bản:** lao cắn mất 1; chết thì 1,7 s đầu chỉ tích tắc, tới 2 s thì nổ làm người đứng cạnh mất máu.

Kèm theo: viền của dơi thường, dơi lửa, dơi băng, dơi máy khép kín (khung 18 → 20 px, đầu cánh chạm mép làm mất viền).

---

## 8. Ốc chuông — Shardlight Geode — **đã duyệt, đã làm** (04/12)

Thay: dơi (1) treo trần của Geode → ốc chuông weight 1 (glint 2 giữ nguyên; "dơi pha lê" bỏ vì trùng glint).

- **Hình:** ốc nhỏ bám ngược dưới trần, vỏ là chuông pha lê tím lam, thân xám nhạt, hai râu.
- **Bò:** chậm dọc trần theo người chơi (~1 ô/s).
- **Ngân (đòn duy nhất):** người chơi ở phía dưới, trong ~4 ô thì dừng, vỏ sáng, hiện vòng tròn mờ bán kính 3
  trong 0,8 s (báo trước) rồi ngân: trong vòng mất 1. Né: bước ra khỏi vòng.
- **Pha lê:** mọi pha lê cộng hưởng trong vòng cũng ngân rồi vỡ, mảnh cắt cả người lẫn quái.
- **Sau khi ngân:** nghỉ 2,5 s. **Máu:** 1. **Không sát thương do chạm.**
- **Kịch bản:** 0,8 s báo trước; trong vòng mất 1; bước ra thì né; pha lê trong vòng vỡ; một nhát chết.

---

## 9. Hải mã thợ săn — Frostdeep Hollows — **đã duyệt, đã làm** (05/12, ý của bạn)

Thay: nhện (1) treo trần của Frostdeep. Nhện là 1/3 suất quái trần: suất trần giảm đúng 1/3 (dơi băng giữ số),
cùng số đó chuyển xuống đất cho hải mã (cánh cụt, yêu tuyết, cáo tuyết giữ số). Cú tuyết bỏ.

- **Hình (của riêng game):** hải mã đứng hai chân, áo parka xanh mũ lông trắng, ria rậm, hai nanh dài, ống thổi
  bằng xương.
- **Giữ khoảng cách:** người chơi tới gần dưới 2,5 ô thì lùi chậm (không lùi xuống hố).
- **Thổi phi tiêu (đòn duy nhất):** phồng má, giơ ống thổi 0,6 s (báo trước) rồi thổi phi tiêu băng bay thẳng tới
  chỗ người chơi đứng lúc giơ; trúng mất 1. Né: bước/nhảy ra khỏi đường bay. Nghỉ 1,8 s giữa hai phát.
- **Máu:** 2 (dẫm được). **Không sát thương do chạm.**
- **Kịch bản:** 0,6 s báo trước; đứng trong đường bay mất 1; nhảy lên thì né; tới gần thì lùi; 2 nhát chết.

---

## 10. Tượng mèo thờ — Sandsunk Tombs — **đã duyệt, đã làm** (05/12)

Thay: dơi (1) treo trần của Sandsunk. Dơi là toàn bộ suất quái trần: suất trần về 0; tượng mèo đứng trên sàn trống
theo một lượt đặt riêng (`templeCatChance`, cách nhau ít nhất 7 ô, xa cửa), cộng thêm vào quái của bảng dưới đất nên
bọ hung, xác ướp, giun cát giữ số. 60 màn: 483 dơi trước, 509 mèo bây giờ. Hồn ma lăng mộ bỏ.

- **Hình:** mèo đá bazan ngồi như tượng thần, vòng cổ vàng, khuyên tai vàng; mắt vàng mờ khi là tượng, xanh sáng khi
  sống dậy.
- **Nhìn thì đứng im:** người chơi quay mặt về phía nó (trong tầm 9 ô, không bị che) thì nó là tượng, không nhúc nhích.
- **Quay lưng:** nó sống dậy, rình theo (2,4 ô/s, không đi xuống hố); tới gần dưới 3,5 ô thì kêu meo, cong lưng, mắt
  rực (0,5 s báo trước) rồi vồ, mất 1. Quay lại nhìn nó lúc đang kêu là nó đứng khựng thành đá (cách né).
- **Máu:** 2, chém được lúc nào cũng được (dẫm được). **Không sát thương do chạm.**
- **Kịch bản:** nhìn thì đứng im; quay lưng thì rình, kêu, vồ trúng mất 1; quay lại lúc kêu thì đứng khựng; 2 nhát chết.

---

## 11. Sứa nấm và kiến ký sinh — Sporegloom — **đã duyệt, đã làm** (05/12)

Thay 1:1 theo weight: sứa nấm (2) thay nhện (1) + dơi (1) trên trần; kiến ký sinh (1) thay rắn (1) dưới đất. Số quái
mỗi khu giữ nguyên. Túi nấm treo và ốc nấm bỏ.

**Sứa nấm**
- **Hình:** mũ nấm phát sáng xanh ngọc, tua rủ dưới; tự phát sáng (bán kính 3 ô) - một nguồn sáng di động trong khu tối.
- **Trôi:** dưới trần, chậm (0,8 ô/s), gặp tường thì quay lại.
- **Quất tua:** trôi qua trên đầu người chơi (trong tầm 5 ô) thì dừng, tua sáng rực 0,5 s (báo trước) rồi quất thẳng
  xuống tới sàn, ai đứng trong cột đó mất 1. Né: đứng lệch ra. Nghỉ 1,6 s rồi trôi tiếp.
- **Máu:** 1 (nhảy lên chém, hoặc ném đồ). **Không sát thương do chạm.**

**Kiến ký sinh**
- **Hình:** kiến nâu đỏ, một cây nấm nhỏ mũ sáng mọc trên lưng, đốm nấm trên bụng.
- **Đi lảo đảo** (nhanh chậm thất thường); tới gần thì gập người (báo trước) rồi lao cắn, mất 1 (như rắn).
- **Chết trên sàn:** xác mọc thành một cây **nấm nảy** (nếu chỗ đó chưa có) - thêm chỗ bật nhảy.
- **Máu:** 1. **Không sát thương do chạm.**

**Kịch bản:** sứa trôi; đứng dưới thì báo trước rồi mất 1; tránh ra thì né; 1 nhát chết. Kiến báo trước rồi cắn;
giết trên sàn thì mọc nấm nảy.

---

## 12. Dê núi, thằn lằn vách, sóc đất canh gác — Sunfall Cliffs — **đã duyệt, đã làm** (05/12)

Thay 1:1 theo weight: dê núi (1) thay rắn (1), sóc đất (1) thay cóc lửa (1) dưới đất; thằn lằn vách (1) thay dơi (1)
trên trần. Số quái giữ nguyên; diều hâu (2/màn) giữ nguyên.

**Dê núi**
- Đi thong thả trên mỏm. Thấy người chơi cùng tầng (trong 7 ô) thì cúi đầu cào chân 0,6 s (báo trước) rồi húc lao
  (9 ô/s, tối đa 9 ô): mất 1 và bị hất văng mạnh (gấp 2,4 lần).
- Không bao giờ tự lao xuống vực: thắng gấp ở mép. Húc vào tường thì choáng 1,2 s.
- **Máu:** 2.

**Thằn lằn vách**
- Bám vách đá gần chỗ của nó (trong 3 ô), không có vách thì bám trần; bò lên xuống chậm.
- Người chơi qua trong tầm 5,5 ô thì xoè mang đỏ 0,5 s (báo trước) rồi phóng vào chỗ người chơi lúc đó; chỉ cú phóng
  cắn, mất 1. Hụt thì rơi xuống nằm ngửa 1 s, rồi chạy dưới đất và phóng tiếp (cùng báo trước, tầm 3,2 ô).
- **Máu:** 1.

**Sóc đất canh gác**
- Đứng thẳng trên mỏm. Thấy người chơi (8 ô) thì đưa tay lên miệng huýt sáo 0,8 s (báo trước); hết tiếng huýt thì con
  diều hâu gần người chơi nhất (trong 18 ô) thấy được người chơi bỏ vòng lượn, kêu rồi lao xuống. Nghỉ 6 s giữa hai lần.
- Giết nó trước khi huýt xong thì không có diều hâu. Sát bên thì cắn (báo trước 0,35 s).
- **Máu:** 1.

**Không sát thương do chạm** cho cả ba.

---

## 13. Rùa rêu — Mossroot Caverns — **đã duyệt, đã làm** (05/12)

Chia weight dưới đất với rắn: rắn 1 + rùa 1 trên cùng suất đất, nên số quái Mossroot giữ nguyên.

- Bò chậm (0,5 ô/s), lưng mọc rêu. Tới gần (1 ô) thì rụt đầu vào mai 0,45 s (báo trước) rồi rướn cổ cắn, mất 1.
- Dẫm lên thì rụt vào mai, không mất máu: rùa thành cái mai nằm trên sàn (một món đồ). Nhặt ném được: trượt xa trên
  sàn, va quái nào thì quái đó mất 1.
- Mai nằm yên 3,5 s thì ló mắt ra (0,9 s cuối, báo trước) rồi rùa bò ra đi tiếp. Đang cầm thì nó nằm yên trong mai.
- **Máu:** 2. **Không sát thương do chạm.**

**Kịch bản:** báo trước rồi cắn mất 1; dẫm thành mai; ném mai hạ rắn; mai ló mắt rồi rùa ra; 2 nhát chết.

---

## 14. Bò cạp dung nham và kỳ nhông lửa — Cinderfall Caldera — **đã duyệt, đã làm** (06/12)

Khu mới, nên không thay con nào: quái đất cóc lửa 1,5 + bò cạp 1,5, quái trần dơi lửa (cóc và dơi lửa là con của Emberdeep
đã bị thay ở đó, nay về Caldera). Kỳ nhông lửa không nằm trong bảng quái: đặt theo lượt riêng trong hồ dung nham rộng từ 3 ô
(`salamanderChance` 0,6). Bỏ hẳn hình người (golem xỉ bị loại khi duyệt).

- **Bò cạp dung nham** (`MagmaScorpion.cs`): những tấm bazan nối bằng đường nứt đỏ, đuôi cong trên lưng với kim nóng chảy.
  Đi tuần qua lại như rắn. Người chơi tới trong tầm thì dừng, giơ đuôi thật cao, kim rực sáng, càng mở (báo 0,5 s) rồi
  chích tới trước qua đầu, mất 1. Lùi ra là né. Dung nham không đốt nó. 2 máu. Không sát thương do chạm.
- **Kỳ nhông lửa** (`Salamander.cs`): trôi chậm dưới mặt dung nham, không gì chạm tới (trừ vụ nổ). Người chơi trong tầm
  7,5 ô thì ngoi đầu 0,3 s, phồng họng 0,5 s (báo trước) rồi khạc một cục magma vòng cầu rơi đúng chỗ người chơi vừa
  đứng, mất 1: bước đi là né. Nghỉ 2,4 s. Lúc ló đầu thì một nhát là chết.
- Kịch bản: "caldera: a fire salamander drifts under the lava ..." (né được và đánh được cả hai con).

---

## Chờ duyệt (thứ tự)

(Trước mỗi ý tưởng: đối chiếu các quái/bẫy đã có của khu để không trùng.)

