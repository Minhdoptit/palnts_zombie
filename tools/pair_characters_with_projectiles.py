"""Choose projectile art for all characters and update the requested Word document."""
from pathlib import Path
from collections import Counter
from copy import deepcopy
from io import BytesIO
from zipfile import ZipFile
import json
import shutil
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

ROOT=Path(__file__).resolve().parents[1]
DEST=ROOT/'Export_Anh_Man_Choi'
DATA=DEST/'doi_chieu_ghep_dan'
sources=json.loads((DATA/'word_sources.json').read_text(encoding='utf-8'))
characters=sources['characters']
bullets={b['id']:b for b in sources['bullets']}

# name | projectile IDs | role | visual justification | firing/activation | palette
RAW='''boo_shroom|3|Bắn bào tử|Mũ nấm tím, thân nhạt và miệng phun nhỏ hợp đám bào tử tím mềm; tránh dùng mảnh kim loại hay lửa che mất vẻ nấm.|Phun từng cụm ngắn, tâm va chạm nhỏ; bụi tím tan nhẹ quanh mục tiêu.|Tím nho – tím nhạt – trắng kem
cabbage_pult|7|Đạn ném cầu vồng|Quả bắp cải nằm sẵn trong giỏ phóng; đạn lá xanh và lõi trắng nối tiếp trực tiếp ngoại hình nhân vật.|Ném bắp cải theo cung; lúc chạm bung lớp lá lớn, sau đó mới đến vụn nhỏ.|Xanh lá non – xanh đậm – trắng ngà
cherry_bomb|73|Nổ tại chỗ|Cặp quả đỏ, lá xanh và gương mặt dữ hợp mẫu quả đỏ nổ bung hạt. Mẫu lựu được chọn làm tham chiếu hiệu ứng trái cây cho cherry.|Kích nổ ngay tại vị trí cây; dùng dịch đỏ và mảnh vỏ quả, không biến cây thành một khẩu súng. Khi dựng asset, thay họa tiết lựu bằng cherry.|Đỏ cherry – xanh lá – chớp trắng hồng
cherry_gatling|53|Bắn liên thanh|Mũ lính tối, cụm nhiều nòng và thân xanh đỏ hợp viên đạn đỏ nhỏ, gọn. Chớp va chạm đỏ trắng dễ đọc khi nhiều viên cùng xuất hiện.|Bắn loạt viên nhỏ; chớp va chạm ngắn, hạn chế khói và kích thước nổ để không che mục tiêu.|Đỏ sẫm – trắng – xanh lá – xám nòng
cherry_peashooter|35|Bắn quả đỏ mềm|Đầu cây có gradient vàng xanh chuyển đỏ và chùm lá lớn; chất liệu quả mọng đỏ hợp hơn viên kim loại. Chọn mẫu dâu làm tham chiếu nước quả và mảnh thịt mềm.|Bắn một viên quả đỏ tròn; mượn cách vỡ mềm của mẫu 35. Asset cuối cần bỏ hình dáng dâu/đài dâu, chuyển thành quả cherry theo nhân vật.|Đỏ quả chín – vàng xanh – trắng hồng
cherry_repeater|73|Bắn đôi đạn quả nổ|Đầu cherry đỏ đậm, miệng nòng đỏ và quả thứ hai phía sau hợp đạn quả đỏ có lõi sáng; hiệu ứng mạnh hơn cherry_peashooter nhưng cùng họ trái cây.|Bắn hai viên đỏ nhỏ liên tiếp; mỗi viên bung hạt và dịch ngắn. Mẫu 73 là tham chiếu nổ; asset cuối dùng vỏ/hạt cherry, không giữ vỏ lựu.|Đỏ cherry – trắng hồng – xanh lá
cherry_sunflower|65,73|Hỗ trợ nắng và nổ cherry|Hai mặt hoa vàng nâu nằm dưới lá/cuống cherry nên cần hai ngôn ngữ: tia nắng vàng cho hỗ trợ và quả đỏ cho pha bùng nổ.|Hạt nhật quang là hiệu ứng hỗ trợ chính; mẫu 73 chỉ dùng cho pha cherry kích hoạt hoặc kết thúc. Không biến toàn bộ nhịp tạo nắng thành đạn gây nổ.|Vàng nắng – nâu hoa – đỏ cherry
exonut|73|Phản kích nổ quả|Thân hạt đỏ nâu lớn, lá cherry trên đỉnh và vai trò chắn đòn hợp một pha nổ quả đỏ dày, nặng hơn cherry shooter.|Đề xuất phản kích khi vỏ chịu đủ lực; nổ từ thân cây, dùng mảnh vỏ đỏ nâu lớn. Không cần bắn liên tục; đổi họa tiết lựu thành vỏ Exonut khi dựng asset.|Đỏ nâu – xanh lá – trắng vàng
fire_gatling|41|Liên thanh hệ lửa|Mũ và mặt cam, nòng đỏ sẫm hợp lõi napalm đỏ cam và tàn lửa; mẫu này phân biệt được với đậu lửa đơn của Fireshooter.|Bắn loạt viên napalm nhỏ; giảm kích thước khói và vòng lửa mỗi viên, chỉ nhấn rõ phát cuối loạt.|Cam cháy – đỏ – vàng trắng – khói nâu
fireshooter|4|Đậu lửa đơn|Đầu cam sáng, miệng nòng cam nâu và đuôi nhỏ tạo một khối lửa tròn rõ ràng; đậu lửa giữ đúng silhouette họ pea.|Bắn đậu lửa đơn, nổ thành lưỡi lửa ngắn và tàn cam; không cần lớp khói đen dày.|Cam – vàng – đỏ nâu
frostfire_pea|4,2|Luân phiên lửa và băng|Cơ thể chia đôi cam và xanh lam nên ghép hai đạn pea cùng hình tròn, khác nguyên tố; tránh một viên màu tím pha trộn làm mất đặc điểm hai nửa.|Luân phiên đậu lửa 04 và đậu băng 02. Giữ hai hiệu ứng độc lập: lửa bùng/tàn cam và băng vỡ/sương lam, không tô chung thành một vụ nổ.|Cam lửa – xanh băng – trắng sáng
garlic|63|Phụt khí đẩy/đổi hướng|Củ tỏi trắng kem, cuống rủ và biểu cảm ngộ nghĩnh hợp luồng khí trắng nhạt. Vòng gió của mẫu 63 diễn tả mùi xộc tốt hơn cầu lửa.|Dùng mẫu 63 làm hiệu ứng phụt khí tại chỗ khi bị cắn hoặc phản kích; asset cuối bỏ tơ/hạt bồ công anh, thay bằng vệt khí cong. Đây không phải cây bắn bom.|Trắng kem – xanh xám rất nhạt – nâu đất
goo_peashooter|84|Đạn dịch tím/độc|Thân tím hồng óng, mắt xoáy và nòng hồng hợp chất lỏng tím có độ dính. Giọt mực cho cảm giác goo rõ hơn tinh thể cứng.|Bắn giọt tím hồng, chạm thì bẹt thành mảng dính và giọt văng ngắn. Chỉ mượn hình/chất liệu mẫu 84; không tự đổi hiệu ứng độc của cây thành cơ chế che mắt.|Tím hồng – tím đậm – chớp trắng
ice_gatling|72|Liên thanh băng|Mũ lam và cụm nòng băng cần mảnh băng sắc, lóe trắng rõ. Sao sương tạo biến thể nhìn mạnh hơn Snowpea mà vẫn cùng bảng màu.|Bắn các tinh thể nhỏ theo loạt, giữ đường bay gọn; vòng khóa băng chỉ xuất hiện ở nhịp kích hoạt, không phủ cả màn sau từng viên.|Lam băng – xanh ngọc – trắng
iceberg|72|Bùng lạnh tại chỗ|Khối cây lam có nhiều gai tinh thể trùng chất liệu với sao sương vỡ; dùng mảnh sắc và sương, không dùng viên quả mềm.|Kích hoạt tỏa lạnh quanh thân hoặc phản kích gần; mảnh băng nhỏ đi thấp, vòng lạnh ngắn để giữ cảm giác cây băng gọn.|Lam đậm – xanh ngọc – trắng lạnh
icestorm|14|Bùng băng diện rộng|Vương miện tinh thể rộng và thân xanh phát sáng cần khối băng cùng lực bung lớn hơn Iceberg. Cầu băng lớn cho nhiều lớp mảnh và sương.|Dùng mẫu 14 làm đỉnh cơn băng tại chỗ: chớp trắng, tảng băng lớn rồi sương thấp. Đây là tham chiếu mỹ thuật, không gán vai trò boss cho cây.|Lam băng – xanh lơ – trắng
jalapeno|30|Bùng lửa theo hàng|Thân quả ớt đỏ, cuống xanh và biểu cảm nóng khớp trực tiếp với quả ớt đang cháy.|Kích hoạt lửa dọc hàng; kéo giãn vệt lửa theo mặt đất và dùng mảnh vỏ ớt/tàn lửa, không biến kỹ năng tức thời thành viên bắn chậm.|Đỏ ớt – cam – vàng trắng – xanh cuống
kernel_pult|8,9|Ngô thường và bơ đặc biệt|Giỏ giữ hạt ngô vàng, thân bắp vàng và lá xanh khớp cả hạt ngô lẫn bơ. Cần giữ hai chất liệu va chạm khác nhau.|Ném hạt ngô thường: nứt/vụn vàng. Pha bơ: mảng dính vàng bẹt, không vỡ giòn. Giữ hai kiểu rõ để nhận biết hiệu ứng khống chế.|Vàng ngô – vàng bơ – xanh lá
melon_pult|10|Ném dưa gây vỡ mạnh|Quả dưa sọc xanh nằm trên giỏ và đầu dưa xanh cùng vật liệu; vỏ cong, thịt đỏ, hạt đen là bộ hiệu ứng đúng nhất.|Ném quả theo cung; tạo một tâm dịch đỏ, mảnh vỏ lớn đi trước rồi đến hạt/giọt nhỏ.|Xanh dưa – đỏ thịt – đen hạt
pea_vine|79|Hỗ trợ bằng đạn dây leo|Thân dạng vòng dây xanh với gai nhỏ hợp hạt có tua hơn quả kim loại. Tua xanh giúp phân biệt với Peashooter đứng riêng.|Đề xuất biến thể bắn hạt dây leo: hạt mở, tua bật ra trói ngắn. Đây là cơ chế hỗ trợ mới; không mặc định đã có trong game hiện tại.|Xanh lá non – xanh đậm – trắng ngà
peashooter|1|Đậu xanh chuẩn|Đầu xanh tròn, nòng xanh đậm và thân lá mềm khớp viên đậu thường xanh bóng; hiệu ứng dịch/vỏ nhỏ giữ vẻ đơn giản dễ đọc.|Bắn từng viên xanh, chạm tạo splat nhỏ; không thêm lửa, băng hoặc khói nổ lớn.|Xanh lá – xanh đậm – trắng highlight
pepperpult|30|Ném ớt lửa|Đầu và giỏ cam cháy, lá chuyển cam nâu thể hiện hệ lửa; ớt cháy giữ đúng nhóm nguyên liệu và màu nóng.|Ném ớt cháy theo cung. Chạm thì phụt lửa ngắn cùng vỏ ớt đỏ cam; giữ nhịp nổ từng quả, khác vệt lửa liên tục của Jalapeno.|Cam cháy – vàng – đỏ ớt
potato_mine|80|Bật nổ đất tại chỗ|Thân khoai vàng nâu sát đất và kíp xám hợp lớp đất/rễ văng từ dưới lên; tránh quả plasma lơ lửng lệch chất liệu.|Dùng mẫu 80 làm tham chiếu hướng bật: nổ ngay dưới chân, đất và mảnh rễ/khoai văng lên. Asset cuối thay mũi giáo rễ bằng mảnh khoai, không thêm đạn bay thường xuyên.|Nâu đất – vàng khoai – chớp trắng vàng
pumpkin|83|Lớp giáp phản kích bí|Vỏ bí cam có mặt đèn lồng khớp trực tiếp mẫu đèn bí ma trơi; mảnh vỏ cam và khói tím làm hiệu ứng nhận diện rõ.|Đề xuất một xung phản kích khi lớp giáp vỡ hoặc kích kỹ năng; không bắn liên tục. Dùng mảnh vỏ bí và một vòng ma trơi ngắn.|Cam bí – vàng sáng – tím khói nhấn nhẹ
repeater|18|Bắn đôi đậu lớn|Cùng thân xanh nhưng đầu lớn, lông mày mạnh hơn Peashooter; đậu lớn cho cảm giác nâng cấp mà không lệch nguyên tố.|Bắn hai viên xanh; giữ tâm splat gọn. Kích thước lớn hơn mẫu thường vừa phải để nhịp đôi không che hình zombie.|Xanh lá sáng – xanh đậm – trắng
snowpea|2|Đậu băng chuẩn|Đầu xanh lơ và các phiến băng sau gáy khớp viên đậu băng tròn, sương và mảnh băng nhỏ.|Bắn từng viên lam; chạm lóe trắng xanh, vụn băng nhỏ rồi sương tan. Giữ nhẹ hơn cơn băng của IceStorm.|Xanh lơ – xanh ngọc – trắng lạnh
spikeweed|71|Gai sát mặt đất|Bụi gai thấp, nền nâu và hàng gai dày hợp một quạt kim sát đất hơn một quả cầu bay ngang.|Dùng mẫu 71 làm nhịp châm gần: các điểm lóe trắng nhỏ dọc vùng gai. Khi dựng asset đổi kim xanh thành vàng ngà giống gai nhân vật; không tạo vụ nổ lớn.|Nâu đất – vàng ngà – chớp trắng
splitpea|1|Đậu hai hướng|Hai đầu nòng xanh đối nghịch là điểm nhận diện chính; cùng một viên đậu xanh giúp người xem chú ý hướng bắn thay vì một nguyên tố mới.|Dùng đậu 01 cho cả trước và sau; phản chiếu hướng bay/va chạm ở nòng sau, không đổi thành hai loại không liên quan.|Xanh lá – xanh đậm – trắng
sunflower|65|Hạt sáng hỗ trợ|Cánh hoa vàng và mặt nâu tròn hợp hạt hướng dương vàng có tia nắng. Hiệu ứng sáng mềm giữ vai trò hỗ trợ.|Dùng hạt nhật quang như hiệu ứng tạo/trao nắng hoặc đánh dấu hỗ trợ. Không mặc định biến Sunflower thành cây gây sát thương.|Vàng nắng – nâu hạt – xanh lá
tallnut|70|Giáp phản kích nặng|Ảnh thực tế là khối đỏ mang mặt nạ giáp xám kiểu bóng bầu dục. Đạn dừa có đai giáp cho đúng cảm giác nặng và bền, hợp hơn đậu xanh.|Đề xuất phản kích bằng hạch bọc giáp hoặc dùng pha vỡ làm hiệu ứng giáp nứt. Khi dựng asset đổi vỏ nâu sang đỏ nâu theo thân, giữ mảnh giáp xám; không biến thành cây bắn nhanh.|Đỏ nâu – xám giáp – vàng trắng
twinflower|65|Hỗ trợ nắng đôi|Hai mặt hoa vàng nâu cùng thân xanh cần hai nhịp hạt nhật quang đồng nhất, không cần pha thêm lửa hay mực.|Mỗi đầu hoa tạo một hạt/quầng sáng vàng, lệch nhịp nhẹ để đọc được hai nguồn. Giữ hiệu ứng hỗ trợ của họ sunflower.|Vàng nắng – nâu hạt – xanh lá
wallnut|27|Vỏ hạt cứng/phản đòn nhẹ|Vỏ hạt vàng nâu, thân bầu tròn và biểu cảm hiền hợp hạt cứng nâu tự nhiên; không có chi tiết nào gợi hệ lửa hoặc điện.|Ưu tiên dùng pha nứt của mẫu 27 khi chịu đòn; nếu làm biến thể phản kích thì chỉ ném hạt nâu chậm. Giữ cây là vật chắn chủ yếu.|Vàng nâu – nâu vỏ – bụi ngà
wintermelon|11|Ném dưa băng|Giỏ chứa dưa lam đóng băng, đầu dưa xanh lạnh và viền tinh thể khớp hoàn toàn dưa băng vỡ.|Ném cầu vồng; vỏ lam và thịt quả bật ra, tuyết vụn theo sau, sương lạnh tản thấp quanh tâm.|Lam băng – xanh ngọc – trắng – đỏ thịt nhẹ
0000_NormalZombie|27|Biến thể ném vật thô|Áo nâu rách, da xanh xám và dáng nghèo trang bị hợp hạt/quả nâu thô, không hợp plasma sáng hoặc đạn quân sự sạch.|Đề xuất biến thể ném hạt cứng nhặt được bằng tay; va chạm nứt và bụi nhỏ. Zombie gốc vẫn là cận chiến nếu không triển khai biến thể.|Nâu áo – nâu hạt – xanh xám
0002_ConeZombie|15|Biến thể ném bóng|Nón giao thông cam là điểm nổi bật; bóng rổ cam có vạch tối cùng sắc độ, tạo một vật ném đơn giản dễ đọc.|Đề xuất zombie ném bóng theo cung thấp; bóng ép rồi nảy, không nổ. Giữ nón trên đầu làm giáp và nhận diện.|Cam nón/bóng – nâu áo – xanh xám
0004_BucketZombie|67|Biến thể tương tác kim loại|Xô xám bạc gợi rõ chất liệu kim loại. Mẫu từ cực có vụn giáp bạc giúp đồng bộ xô và hiệu ứng, dù lõi có đỏ lam làm điểm nhấn.|Đề xuất biến thể bắn/ném hạt từ hoặc phát xung kim loại; mảnh bạc bị hút về tâm. Không tự coi đây là kỹ năng của zombie gốc.|Xám thép – xanh xám – đỏ/lam nhấn nhỏ
0035_Gargantuar|20|Biến thể ném khối nặng|Thân khổng lồ, đai nâu và chùy gỗ cần đạn to, nặng, chất liệu thô. Dừa khổng lồ có mảnh vỏ lớn và vòng lực hợp hơn đậu nhỏ.|Đề xuất ném dừa nặng theo cung chậm hoặc dùng cùng ngôn ngữ mảnh gỗ khi đập chùy; cho thời gian báo trước, không biến thành súng liên thanh.|Nâu gỗ – nâu vỏ – xám xanh – trắng cơm dừa
0037_ImpZombie|47|Biến thể ném lõi táo|Thân nhỏ và áo đỏ hợp vật ném đỏ trắng nhỏ, nhẹ. Lõi táo tạo nét nghịch ngợm và khác hẳn khối nặng của Gargantuar.|Đề xuất ném lõi táo nhanh, cung ngắn; vỡ thịt trắng và vỏ đỏ gọn. Đây là biến thể tầm xa đề xuất, không thay hành vi Imp mặc định.|Đỏ áo/vỏ táo – trắng ngà – nâu hạt
0087_IronConeZombie|57|Biến thể phi tiêu xuyên giáp|Mũ nón kim loại bạc nhọn và viền đỏ hợp phi tiêu bạc có đầu sắc; hình tam giác của đạn nhắc lại silhouette nón.|Đề xuất phi tiêu kim loại tốc độ vừa: lóe trắng, vụn giáp và đường xuyên rõ. Giữ nón trên đầu, không minh họa zombie tự ném mất phần giáp.|Xám bạc – trắng – đỏ viền – xanh xám'''

choices={}
for line in RAW.splitlines():
    name,ids,role,why,mode,palette=line.split('|')
    choices[name]={'ids':[int(n) for n in ids.split(',')],'role':role,'why':why,'mode':mode,'palette':palette}
assert len(choices)==39
assert {c['name'] for c in characters[:39]}==set(choices)
assert all(i in bullets for c in choices.values() for i in c['ids'])

def preview(record):
    image=Image.open(DATA/record['image']).convert('RGBA')
    crop=record.get('crop')
    if crop:
        w,h=image.size
        image=image.crop((round(w*int(crop.get('l',0))/100000),round(h*int(crop.get('t',0))/100000),round(w*(1-int(crop.get('r',0))/100000)),round(h*(1-int(crop.get('b',0))/100000))))
    return image

grid_cache={}
def impact_record(bullet_id):
    record=deepcopy(next(p for p in bullets[bullet_id]['pictures'] if p.get('crop')))
    # Some original sheets have slightly unequal row heights. Crop at their actual
    # grid lines in Word so no neighboring projectile leaks into a character card.
    if record['image'] not in grid_cache:
        with Image.open(DATA/record['image']) as im:
            pixels=np.array(im.convert('RGB'))
        dark=pixels.max(axis=2)<95
        def groups(values):
            result=[]
            for value in values:
                if not result or value>result[-1][-1]+1: result.append([int(value)])
                else: result[-1].append(int(value))
            return result
        horizontal=groups(np.flatnonzero(dark.mean(axis=1)>.72))
        vertical=groups(np.flatnonzero(dark.mean(axis=0)>.72))
        grid_cache[record['image']]=(pixels.shape[1],pixels.shape[0],horizontal,vertical)
    w,h,horizontal,vertical=grid_cache[record['image']]
    if len(horizontal)==7:
        row=round(int(record['crop'].get('t',0))*6/100000)
        top=horizontal[row][-1]+2; bottom=horizontal[row+1][0]-1
        record['crop']['t']=str(round(top/h*100000))
        record['crop']['b']=str(round((h-bottom)/h*100000))
    if len(vertical)==3:
        col=1 if int(record['crop'].get('l',0))>0 else 0
        left=vertical[col][-1]+2; right=vertical[col+1][0]-1
        record['crop']['l']=str(round(left/w*100000))
        record['crop']['r']=str(round((w-right)/w*100000))
    return record

def inspections():
    ids=sorted({i for c in choices.values() for i in c['ids']})
    font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',18)
    for start in range(0,len(ids),12):
        sheet=Image.new('RGB',(1200,1560),'#eeeeee'); draw=ImageDraw.Draw(sheet)
        for j,number in enumerate(ids[start:start+12]):
            x=(j%2)*600; y=(j//2)*260
            title=bullets[number]['name']
            draw.text((x+10,y+4),title[:58],font=font,fill='black')
            im=preview(impact_record(number)); im.thumbnail((580,225))
            sheet.paste(im,(x+(600-im.width)//2,y+30+(225-im.height)//2),im)
        sheet.save(DATA/f'bullets_selected_inspect_{start//12+1:02d}.png')
    print(f'Selected {len(ids)} distinct projectile templates for 39 characters.')

def add_picture(container,record,width,height=None,incoming=False):
    path=DATA/record['image']
    crop=dict(record.get('crop') or {})
    if incoming and crop:
        left=int(crop.get('l',0)); right=int(crop.get('r',0))
        span=100000-left-right
        crop['r']=str(round(100000-left-span*.34))
    with Image.open(path) as im: w,h=im.size
    visible_w=w*(1-(int(crop.get('l',0))+int(crop.get('r',0)))/100000)
    visible_h=h*(1-(int(crop.get('t',0))+int(crop.get('b',0)))/100000)
    draw_width=width
    draw_height=width*visible_h/visible_w
    if height and draw_height>height:
        draw_width*=height/draw_height; draw_height=height
    p=container.add_paragraph()
    p.alignment=WD_ALIGN_PARAGRAPH.CENTER
    pic=p.add_run().add_picture(str(path),width=Inches(draw_width),height=Inches(draw_height))
    if crop:
        rect=OxmlElement('a:srcRect')
        for k,v in crop.items(): rect.set(k,str(v))
        pic._inline.graphic.graphicData.pic.blipFill.insert(1,rect)
    return pic

def note(container,label,text):
    p=container.add_paragraph(); p.add_run(label+' ').bold=True; p.add_run(text)
    return p

def build():
    document=Document()
    section=document.sections[0]
    section.top_margin=section.bottom_margin=Inches(.55)
    section.left_margin=section.right_margin=Inches(.65)
    normal=document.styles['Normal']; normal.font.name='Arial'; normal.font.size=Pt(10)
    normal.paragraph_format.space_after=Pt(4); normal.paragraph_format.line_spacing=1.0
    for name,size in [('Heading 1',16),('Heading 2',12)]:
        document.styles[name].font.name='Arial'; document.styles[name].font.size=Pt(size)
        document.styles[name].font.color.rgb=RGBColor.from_string('176B66')
    footer=section.footer.paragraphs[0]; footer.add_run('Nhân vật • Đạn • Hiệu ứng phù hợp | Trang ')
    field=OxmlElement('w:fldSimple'); field.set(qn('w:instr'),'PAGE'); footer._p.append(field)
    document.add_heading('Nhân vật, đạn và hiệu ứng được chọn',0)
    document.add_paragraph('33 cây • 6 zombie • giữ đủ 3 ảnh bộ phận/atlas gốc')
    document.add_paragraph('Đối chiếu trực tiếp ảnh nhúng trong ANH_NHAN_VAT.docx với hình và mô tả của 91_LOAI_DAN_MOI_LOAI_CO_HINH_NO_VO_RIENG.docx. Chọn theo màu sắc, chất liệu, hình dáng và vai trò; không cố gán mỗi nhân vật một loại đạn khác nhau.')
    document.add_paragraph('Mỗi nhân vật có ảnh gốc, đạn được chọn, hình va chạm/nổ/vỡ ngay trong mục đó và lý do phối hợp. Mã đạn giữ nguyên số trong danh mục 91 mục để tra cứu.')
    document.add_paragraph('Đây là đề xuất thiết kế. Các cây hỗ trợ/phòng thủ và zombie cận chiến có ghi rõ cách dùng hiệu ứng hoặc biến thể phản kích, không khẳng định đã có kỹ năng bắn trong game. Với mẫu cần đổi hình nguyên liệu hoặc màu, ghi rõ phần cần chuyển khi dựng asset; ảnh ở đây giữ đúng mẫu trong file đạn.')
    document.add_heading('Bảng chọn nhanh',1)
    table=document.add_table(rows=1,cols=3); table.style='Light Shading Accent 1'
    for cell,label in zip(table.rows[0].cells,['Nhân vật','Mẫu đạn đã chọn','Cách dùng']): cell.text=label
    for c in characters[:39]:
        choice=choices[c['name']]
        values=[c['name'],'; '.join(bullets[i]['name'] for i in choice['ids']),choice['role']]
        for cell,value in zip(table.add_row().cells,values):
            cell.text=value
            for p in cell.paragraphs:
                for run in p.runs: run.font.size=Pt(8)
    for index,c in enumerate(characters[:39],1):
        choice=choices[c['name']]
        document.add_page_break()
        document.add_heading(f'{index:02d}. {c["name"]}',1)
        document.add_paragraph(('CÂY' if index<=33 else 'ZOMBIE — BIẾN THỂ ĐỀ XUẤT')+' • '+choice['role'])
        hero=document.add_table(rows=1,cols=2)
        left,right=hero.rows[0].cells
        left.paragraphs[0].text='Ảnh nhân vật gốc'
        add_picture(left,c,2.5,1.7)
        right.paragraphs[0].text='Đạn phù hợp được chọn'
        for number in choice['ids']:
            p=right.add_paragraph(bullets[number]['name']); p.runs[0].bold=True
            bullet=bullets[number]
            original=next((p for p in bullet['pictures'] if not p.get('crop')),None)
            add_picture(right,original or impact_record(number),1.35,.55,incoming=original is None)
        note(document,'Vì sao chọn:',choice['why'])
        note(document,'Bảng màu:',choice['palette'])
        note(document,'Cách dùng theo nhân vật:',choice['mode'])
        document.add_heading('Đạn đang bay → va chạm → nổ/vỡ hoặc tiếp tục',2)
        if len(choice['ids'])==1:
            number=choice['ids'][0]
            add_picture(document,impact_record(number),6.0,2.30)
            effect=next(p for p in bullets[number]['paragraphs'] if p.startswith('Nổ/vỡ như thế nào:'))
            note(document,f'Hiệu ứng mẫu {number:02d}:',effect.split(':',1)[1].strip())
        else:
            impacts=document.add_table(rows=1,cols=2)
            for cell,number in zip(impacts.rows[0].cells,choice['ids']):
                cell.paragraphs[0].text=bullets[number]['name']
                add_picture(cell,impact_record(number),2.9,1.25)
                effect=next(p for p in bullets[number]['paragraphs'] if p.startswith('Nổ/vỡ như thế nào:'))
                p=cell.add_paragraph(effect.split(':',1)[1].strip())
                for run in p.runs: run.font.size=Pt(9)
        p=document.add_paragraph('Nguồn ảnh nhân vật: '+c['source'])
        for run in p.runs: run.font.size=Pt(7)
    document.add_page_break()
    document.add_heading('Phụ lục: bộ phận và atlas gốc',1)
    document.add_paragraph('Ba ảnh dưới là tài nguyên dựng hình, không phải ba nhân vật mới. Chúng kế thừa lựa chọn của nhân vật tương ứng.')
    appendix_links={'cherry_peashooter_parts':'cherry_peashooter','a1_peashooter_atlas':'peashooter','b1_basiczombie_atlas':'0000_NormalZombie'}
    for c in characters[39:]:
        document.add_heading(c['name'],2)
        add_picture(document,c,6,1.6)
        parent=appendix_links[c['name']]
        document.add_paragraph('Tham chiếu '+parent+' — '+', '.join(bullets[n]['name'] for n in choices[parent]['ids']))
    path=DEST/'ANH_NHAN_VAT_KEM_DAN_VA_HIEU_UNG.docx'
    document.save(path)
    check=Document(path)
    assert len(check.inline_shapes)==126,(len(check.inline_shapes),126)
    assert len([p for p in check.paragraphs if p.style.name=='Heading 1'])==41
    with ZipFile(path) as archive:
        assert archive.testzip() is None
    # Keep a permanent original before replacing the requested file.
    backup=DEST/'ANH_NHAN_VAT_GOC_TRUOC_KHI_GHEP_DAN.docx'
    if not backup.exists(): shutil.copy2(DEST/'ANH_NHAN_VAT.docx',backup)
    shutil.copy2(path,DEST/'ANH_NHAN_VAT.docx')
    (DATA/'lua_chon_39_nhan_vat.json').write_text(json.dumps(choices,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({'characters':39,'projectile_assignments':sum(len(v['ids']) for v in choices.values()),'distinct_templates':len({n for v in choices.values() for n in v['ids']}),'embedded_images':len(check.inline_shapes),'updated':str(DEST/'ANH_NHAN_VAT.docx'),'review_copy':str(path),'backup':str(backup)},ensure_ascii=True,indent=2))

if __name__=='__main__':
    if '--inspect' in sys.argv: inspections()
    else: build()
