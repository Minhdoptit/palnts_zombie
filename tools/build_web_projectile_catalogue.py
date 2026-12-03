"""Download the public PvZ projectile gallery and create a sourced Word catalogue."""
from pathlib import Path
from urllib.parse import urljoin, unquote
from concurrent.futures import ThreadPoolExecutor
from zipfile import ZipFile
import json
import re
import time
import requests
from bs4 import BeautifulSoup
from PIL import Image
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Export_Dan_Web_Va_Sang_Tao'
OUT.mkdir(exist_ok=True)
WEB = OUT / 'anh_web'
WEB.mkdir(exist_ok=True)
BASE = 'https://plantsvszombies.wiki.gg'
SOURCE = BASE + '/wiki/Projectiles'
VI_NAMES = '''Đậu thường|Đậu băng|Bào tử|Đậu lửa|Gai xương rồng|Ngôi sao|Bắp cải|Hạt ngô|Bơ|Dưa hấu|Dưa hấu băng|Bắp ngô pháo|Cầu lửa Zomboss|Cầu băng Zomboss|Bóng rổ zombie|Boomerang|Bắp cải lớn|Đậu lớn|Dừa|Dừa khổng lồ|Đậu khổng lồ|Cầu plasma|Cầu plasma lớn|Củ bowling xanh ngọc|Củ bowling xanh dương|Củ bowling cam|Hạt quả|Tên lửa chuối|Kim dẫn đường|Ớt cháy|Củ cải Thụy Điển|Hạt nổ|Ngòi chích|Hạt A.K.E.E.|Dâu tây bay|Bào tử Spore-shroom|Đậu đá nguyên thủy|Cánh Nightshade|Cánh Nightshade cường hóa|Trái tim nở|Đậu napalm|Nụ Dusk Lobber thường|Nụ Dusk Lobber cấp 3|Nụ Dusk Lobber cấp 7–10|Nụ Dusk Lobber khổng lồ|Đậu điện|Lõi táo|Siêu táo|Đậu bóng tối|Đậu bóng tối Plant Food chưa cường hóa|Đậu bóng tối Plant Food cường hóa|Đạn vàng|Đạn đỏ|Luồng lạnh'''.split('|')

NEW = '''Đậu tụ điện|Viên xanh lam có ba vòng điện vàng.|Bay thẳng, tích điện sau mỗi lần trúng; lần thứ ba phóng sang tối đa 2 mục tiêu gần.|20 sát thương trực tiếp; điện lan 10; dấu điện tồn tại 3 giây.|Chống cụm nhỏ; mỗi zombie chỉ nhận một lần điện lan mỗi phát.
Mật ong níu chân|Giọt hổ phách có sợi mật kéo dài.|Bắn cầu vồng; để lại vũng mật đường kính 1 ô trong 3 giây.|10 sát thương; giảm tốc 25% trong vũng.|Khống chế lối vào; không cộng dồn nhiều vũng cùng loại.
Hạt gai xuyên giáp|Mũi bạc nhọn, hai cánh lá cứng.|Bay thẳng, xuyên 2 mục tiêu, mất 40% lực sau lần đầu.|30 sát thương; cộng 10 khi mục tiêu còn giáp.|Trị zombie đội giáp; không bỏ qua toàn bộ giáp.
Lá hồi quy|Lưỡi liềm lá xanh, gân lá sáng.|Bay xa 4 ô rồi quay về cây; mỗi lượt chạm tối đa 3 zombie.|15 sát thương/lượt; cùng zombie tối đa 2 lần.|Tấn công hai lượt; biến mất nếu cây nguồn bị hủy.
Quả trọng lực|Quả tím có vành quỹ đạo nghiêng.|Bắn cầu vồng; tạo vùng hút nhỏ kéo zombie về tâm.|25 sát thương; hút 0,25 ô trong 0,6 giây.|Gom cụm để phối hợp đạn nổ; boss miễn kéo.
Hạt lăng kính|Tinh thể hồng trong suốt, lõi trắng.|Chạm mục tiêu thì tách 3 mảnh theo quạt phía trước.|20 sát thương chính, 8/mảnh; mảnh không tách tiếp.|Dọn nhóm phía sau; không cho mảnh trúng lại mục tiêu chính.
Bong bóng thủy áp|Bong bóng xanh chứa một hạt trắng.|Bay chậm, bọc mục tiêu nhỏ rồi vỡ thành giọt.|15 sát thương; giữ chân 0,7 giây; tối đa một bóng/mục tiêu.|Ngắt tiến quân; zombie lớn chỉ bị giảm tốc 15%.
Sồi dung nham|Quả sồi nứt cam, khe đỏ phát sáng.|Bay cầu vồng; để lại một đốm nóng dưới điểm chạm.|30 trực tiếp; 5/giây trong 3 giây ở vùng 0,6 ô.|Giữ vùng; tối đa 2 vùng nóng trên một ô.
Bồ công anh lốc|Chùm tơ trắng có luồng xoáy bạc.|Bay thẳng, lốc cuốn nhẹ zombie lùi về phía phải.|10 sát thương; đẩy 0,3 ô, hồi miễn đẩy 3 giây.|Câu giờ; boss và zombie đang đào đất miễn đẩy.
Nang bào tử ký sinh|Nang xanh có ba đốm phát sáng.|Đạn cầu vồng gắn mầm lên zombie; hết thời gian thì nổ một lần.|10 trực tiếp; sau 3 giây nổ 20 trong 0,7 ô.|Dồn sát thương trễ; một mầm/mục tiêu, không sinh đạn vô hạn.
Hạt nhật quang|Hạt hướng dương vàng có hào quang.|Bay thẳng, đánh dấu mục tiêu để hỗ trợ thu nắng.|20 sát thương; nếu mục tiêu chết trong 2 giây có 20% rơi 5 nắng.|Hỗ trợ kinh tế; tối đa 15 nắng/cây mỗi 10 giây.
Đậu nhật thực|Cầu tím đen, mép vàng hình trăng.|Bay thẳng, phát nổ khi gặp mục tiêu mang dấu sáng.|20 thường; thêm 15 nếu có dấu nhật quang và tiêu thụ dấu.|Combo hai cây; không tự tạo dấu và kích nổ trong cùng phát.
Hạt từ cực|Hạt kim loại chia đỏ và xanh.|Bay thẳng; bám giáp rồi phát xung kéo một mảnh giáp.|15 sát thương; giảm thêm 20 độ bền giáp sau 1 giây.|Chống giáp; khi giáp đã mất chỉ gây sát thương thường.
Giọt cam ăn mòn|Giọt cam có khói xanh nhạt.|Bay cầu vồng; phủ axit lên giáp, không làm chậm.|10 trực tiếp; giảm giáp 5/giây trong 4 giây.|Hỗ trợ phá giáp; không chuyển lượng phá giáp thành sát thương máu.
Hạch khoan|Vỏ óc chó nhọn như mũi khoan.|Bay thẳng, dừng khoan mục tiêu trong 0,6 giây rồi biến mất.|6 lần chạm, mỗi lần 5 sát thương.|Đánh một mục tiêu; không kích hiệu ứng trúng đòn 6 lần.
Dừa giáp bật|Quả dừa đai vỏ cứng, vệt nâu.|Bắn cầu vồng; nảy thêm 1 lần về phía sau mục tiêu đầu.|40 lần đầu; 20 lần nảy trong cùng hàng.|Dọn hàng sau; không khóa lại mục tiêu đã bị đánh.
Quạt gai xương rồng|Bó 5 kim xanh ngọc xòe quạt.|Bắn 5 kim theo góc hẹp trong cùng hành lang.|6 sát thương/kim; tối đa 3 kim gây sát thương lên một zombie.|Cận chiến chống cụm; khống chế sát thương áp sát.
Sao sương vỡ|Sao băng xanh có 6 nhánh trong suốt.|Bay thẳng, nổ sương khi tích đủ 3 dấu lạnh.|15 sát thương; dấu lạnh 3 giây, đủ 3 thì đóng băng 0,8 giây.|Khống chế theo nhịp; miễn đóng băng lại 4 giây.
Lựu hẹn giờ|Quả lựu đỏ có cuống như ngòi.|Bắn cầu vồng, nằm trên đất 1 giây rồi vỡ thành hạt.|45 sát thương vùng bán kính 0,8 ô.|Đánh vị trí dự đoán; zombie có thể đi khỏi vùng trước khi nổ.
Nho chuyền cụm|Quả nho tím có cuống xoắn.|Nảy giữa tối đa 4 zombie gần nhau, không quay lại mục tiêu cũ.|24, 18, 12, 6 sát thương theo thứ tự.|Chống đàn; yếu khi chỉ còn một zombie.
Bắp bung hạt|Hạt ngô vàng nứt thành bắp trắng.|Bay cầu vồng; phát đầu gắn hạt, phát sau làm hạt bung.|15 trực tiếp; bung thêm 20 trong 0,5 ô.|Dồn hai phát; hạt chờ chỉ tồn tại 2 giây.
Phi tiêu tre xoắn|Mũi tre xanh có rãnh xoắn.|Bay thẳng, tăng lực theo quãng đường trước khi trúng.|15 cơ bản; thêm 5 mỗi ô, trần 35.|Đánh tầm xa; yếu khi zombie đã áp sát.
Hạt cộng hưởng|Hạt đồng có ba vòng âm xanh.|Xung thẳng chạm tối đa 3 mục tiêu, đánh dấu cộng hưởng.|10 sát thương; đủ 3 dấu gây thêm 25 rồi xóa dấu.|Phối hợp nhiều cây; dấu tồn tại 2 giây.
Hạt đồng hồ|Hạt đồng hình mặt số xanh lam.|Bay chậm; tạo trường nhịp chậm trên mặt đất.|10 sát thương; giảm tốc và nhịp ăn 15% trong 2 giây.|Bảo vệ cây chắn; không chồng thêm với trường cùng loại.
Hạt dây leo trói|Hạt lục kéo một tua cuộn.|Bay cầu vồng, mọc tua quấn chân đúng một zombie.|15 sát thương; trói 1 giây.|Giữ mục tiêu; zombie lớn chỉ bị giảm tốc 20%.
Mũi rễ xuyên đất|Mũi rễ nâu có mảnh đất văng.|Đi ngầm dọc một hàng, trồi lên tại zombie gần nhất.|30 sát thương, không va đồ vật trên mặt đất khi đang ngầm.|Chống mục tiêu sau vật cản; không đánh mục tiêu bay.
Đĩa cánh hồng|Đĩa đỏ ruby ghép nhiều cánh.|Lướt thẳng, cắt một mục tiêu rồi vỡ thành cánh bay tản.|25 trực tiếp; chảy máu 3/giây trong 3 giây.|Đánh máu trực tiếp bằng hiệu ứng; một vết cùng loại/mục tiêu.
Chuối vòng cung|Quả chuối vàng có vệt cong dài.|Bay vòng cung sang hàng trên rồi trở về hàng ban đầu.|20 sát thương/lượt; tổng tối đa 3 mục tiêu.|Đánh chéo hàng; hàng biên chỉ bay vào phía trong sân.
Đèn bí ma trơi|Cầu đèn bí cam có lõi tím.|Bay chậm, khi chạm phát xung khiến một zombie đổi hàng.|20 sát thương; đổi tối đa 1 hàng lân cận hợp lệ.|Phá đội hình; boss miễn đổi hàng, không đẩy ra ngoài sân.
Giọt mực che mắt|Giọt tím có tua mực đen.|Bay cầu vồng, bám mặt zombie đang dùng kỹ năng đặc biệt.|10 sát thương; trì hoãn kỹ năng chủ động 1 giây.|Khắc chế kỹ năng; không tắt đi bộ hay đòn ăn thường.
Chùm muối kết tinh|Cụm tinh thể trắng có cạnh xanh.|Bay thẳng, tạo lớp giòn khiến phát kế tiếp mạnh hơn.|15 trực tiếp; đòn kế tiếp cộng 10 sát thương, tiêu thụ dấu.|Hỗ trợ tập trung hỏa lực; dấu 2 giây và không cộng chồng.
Viên bạc hà đảo nhịp|Viên sọc đỏ trắng có vệt xanh.|Bay thẳng; luân phiên hai chế độ theo từng lần bắn.|Phát lẻ 25 sát thương; phát chẵn 10 và giảm tốc 20% trong 1 giây.|Nhịp bắn có chủ ý; không đồng thời nhận cả hai lợi ích.
Hạt phong lượn|Hạt nâu có hai cánh lá đỏ.|Lượn theo đường chữ S, chọn zombie gần nhất trong 2 hàng.|18 sát thương; chỉ khóa mục tiêu một lần khi bắn.|Bắn hỗ trợ hàng cạnh; hủy nếu không còn mục tiêu hợp lệ.
Nang nhựa xanh|Viên nhựa lam trong, đuôi kéo sợi.|Bay cầu vồng, dính lên zombie và tạo dây nối mặt đất.|10 trực tiếp; sau khi mục tiêu đi 0,5 ô dây đứt gây thêm 25.|Phạt di chuyển; dây tự hết sau 4 giây nếu zombie đứng yên.
Hạt đom đóm|Hạt vàng xanh có ba đốm sáng quanh.|Bay thẳng, gắn dấu soi sáng giúp đạn sau ưu tiên khóa.|15 trực tiếp; trong 3 giây đạn dẫn đường chọn mục tiêu này trước.|Điều phối hỏa lực; không làm đạn thường tự dẫn đường.
Hạt cà phê tăng áp|Hạt cà phê nâu có vệt vàng nhanh.|Tích lực ở nòng rồi bắn một phát tốc độ cao.|35 sát thương; mỗi lần bắn cần nạp 1,5 giây.|Bắn chính xác; không tăng nhịp vô hạn theo tốc độ game.
Thiên thạch thanh long|Cầu tím có vảy xanh, đuôi sao tím.|Bắn cao tới ô được chọn; tách hai mảnh rơi vào hai ô kề.|35 tại tâm; 15 mỗi mảnh, không trúng lại tâm.|Dọn vùng rộng; cảnh báo điểm rơi 0,8 giây cho cả ba vùng.'''

def hyperlink(paragraph, text, url):
    rel = paragraph.part.relate_to(url, 'http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink', is_external=True)
    element = OxmlElement('w:hyperlink'); element.set(qn('r:id'), rel)
    run = OxmlElement('w:r'); props = OxmlElement('w:rPr')
    color = OxmlElement('w:color'); color.set(qn('w:val'), '166A85'); props.append(color)
    run.append(props); txt = OxmlElement('w:t'); txt.text = text; run.append(txt); element.append(run)
    paragraph._p.append(element)

def collect():
    response = requests.get(SOURCE, timeout=40); response.raise_for_status()
    content = BeautifulSoup(response.text, 'html.parser').select_one('.mw-parser-output')
    rows = []
    for i, img in enumerate(content.select('img'), 1):
        src = urljoin(BASE, img['src'])
        original = re.sub(r'/images/thumb/(.+?)/[^/]+$', r'/images/\1', src.split('?')[0])
        rows.append({'id': i, 'name': img.get('alt', f'Projectile {i}'), 'image_url': original, 'thumbnail_url': src,
                     'file_page': urljoin(BASE, img.find_parent('a')['href']), 'source': SOURCE})
    def download(row):
        dest = WEB / f"{row['id']:02d}.png"
        errors = []
        for url in [row['image_url'], row['thumbnail_url']]:
            try:
                r = requests.get(url, timeout=35); r.raise_for_status()
                dest.write_bytes(r.content)
                with Image.open(dest) as im:
                    im.load()
                    im.convert('RGBA').save(dest)
                row['download_url'] = url
                row['image'] = dest.relative_to(OUT).as_posix()
                return row
            except Exception as exc:
                errors.append(str(exc))
        row['error'] = '; '.join(errors)
        return row
    with ThreadPoolExecutor(max_workers=6) as executor:
        rows = list(executor.map(download, rows))
    (OUT / 'nguon_anh_web.json').write_text(json.dumps(rows, ensure_ascii=False, indent=2), encoding='utf-8')
    print(f"Web entries: {len(rows)}; downloaded: {sum('image' in r for r in rows)}", flush=True)
    return rows

def picture(doc, path, maxw=5.8, maxh=1.25):
    with Image.open(path) as im:
        w, h = im.size
    scale = min(maxw/w, maxh/h)
    doc.add_picture(str(path), width=Inches(w*scale), height=Inches(h*scale))

def build(rows):
    ideas = [line.split('|') for line in NEW.splitlines() if line.strip()]
    assert len(ideas) == 37 and len({i[0] for i in ideas}) == 37
    total = len(rows) + len(ideas)
    assert total >= 50
    doc = Document()
    sec = doc.sections[0]; sec.top_margin = sec.bottom_margin = Inches(.65)
    footer = sec.footer.paragraphs[0]
    footer.add_run('Danh mục đạn • Trang ')
    page_number = OxmlElement('w:fldSimple'); page_number.set(qn('w:instr'), 'PAGE')
    footer._p.append(page_number)
    normal = doc.styles['Normal']; normal.font.name = 'Arial'; normal.font.size = Pt(10)
    normal.paragraph_format.space_after = Pt(5)
    doc.add_heading(f'{total} MỤC ĐẠN VÀ BIẾN THỂ', 0)
    doc.add_paragraph('Tổng hợp ảnh từ web • Ý tưởng thiết kế mới • 02/12/2026')
    doc.add_paragraph(f'{len(rows)} mục ảnh tham khảo từ danh mục Projectiles của Plants vs. Zombies Wiki và 37 ý tưởng sáng tạo cho game phòng thủ theo hàng. Các mục web có cả đạn cơ bản, biến thể Plant Food/cấp độ, đạn zombie và boss; không tương đương 54 cơ chế gốc khác nhau.')
    doc.add_paragraph('Phạm vi tìm kiếm là đạn phù hợp với dự án Plants vs. Zombies hiện tại. Không thể xác nhận đã bao quát mọi loại đạn trên mọi trang web; tài liệu lấy đầy đủ các mục có ảnh trong danh mục nguồn đã khảo sát.')
    p = doc.add_paragraph('Danh mục nguồn: '); hyperlink(p, 'Projectiles — Plants vs. Zombies Wiki', SOURCE)
    doc.add_paragraph('Ảnh web được nhúng trực tiếp; link trang tệp dưới từng mục giúp xem nguồn, tác giả và thông tin giấy phép. Ý tưởng mới chưa được tích hợp vào code game; toàn bộ chỉ số đề xuất cần thử nghiệm cân bằng.')
    doc.add_heading('Mục lục nhanh', 1)
    table = doc.add_table(rows=1, cols=3); table.style = 'Light Shading Accent 1'
    for cell, label in zip(table.rows[0].cells, ['Số', 'Tên', 'Phân loại']): cell.text = label
    for row in rows:
        cells = table.add_row().cells
        title = VI_NAMES[row['id']-1] + ' / ' + row['name']
        for cell, text in zip(cells, [str(row['id']), title, 'Tham khảo web / có ảnh']): cell.text = text
    for j, idea in enumerate(ideas, 1):
        cells = table.add_row().cells
        for cell, text in zip(cells, [str(len(rows)+j), idea[0], f'Ý tưởng mới • hình {j:02d}']): cell.text = text
    doc.add_page_break()
    doc.add_heading(f'Phần A — {len(rows)} mục đạn lấy từ web', 1)
    doc.add_paragraph('Giữ tên gốc của nguồn để tra cứu chính xác. Các mục Big/Giant/Plant Food và cấp độ là biến thể, được liệt kê riêng theo danh mục gốc. Ảnh chỉ thể hiện ngoại hình; tài liệu không gán chỉ số của một phiên bản game cho tất cả phiên bản.')
    for row in rows:
        doc.add_heading(f"{row['id']:02d}. {VI_NAMES[row['id']-1]} / {row['name']}", 2)
        if 'image' in row:
            picture(doc, OUT / row['image'], maxw=3, maxh=1.05)
        else:
            doc.add_paragraph('Không tải được ảnh; xem link nguồn dưới đây.')
        p = doc.add_paragraph(); hyperlink(p, 'Trang ảnh gốc và thông tin quyền sử dụng', row['file_page'])
        p = doc.add_paragraph(); hyperlink(p, 'Xem trong danh mục đạn', row['source'])
        if row['id'] in (24, 25, 26):
            doc.add_paragraph('Nhóm củ Bowling Bulb: củ nảy qua zombie và có thể chuyển hàng. Ba màu là các biến thể của cùng một nhóm đạn.')
            p = doc.add_paragraph(); hyperlink(p, 'Đối chiếu cơ chế Bowling Bulb trên Fandom', 'https://plantsvszombies.fandom.com/wiki/Bowling_Bulb')
        if row['id'] == 29:
            doc.add_paragraph('Kim Homing Thistle có khả năng điều chỉnh đường bay theo mục tiêu; không phải đạn xuyên nhiều zombie.')
            p = doc.add_paragraph(); hyperlink(p, 'Đối chiếu cơ chế Homing Thistle trên Fandom', 'https://plantsvszombies.fandom.com/wiki/Homing_Thistle?page=1')
    doc.add_page_break()
    doc.add_heading('Phần B — 37 ý tưởng đạn sáng tạo', 1)
    doc.add_paragraph('Mã hình 01–37 dưới đây tương ứng số trên bảng concept ở phụ lục. Đây là thiết kế đề xuất và các cách kết hợp cơ chế; không tuyên bố những mô típ như điện, lửa hoặc boomerang chưa từng xuất hiện ở trò chơi khác.')
    for j, (name, visual, flight, stats, role) in enumerate(ideas, 1):
        doc.add_heading(f'{len(rows)+j:02d}. {name} • Concept {j:02d}', 2)
        for label, text in [('Hình dáng', visual), ('Cách bay và hiệu ứng', flight), ('Thông số thử nghiệm', stats), ('Vai trò và giới hạn', role)]:
            p = doc.add_paragraph(); p.add_run(label + ': ').bold = True; p.add_run(text)
    art = OUT / 'concept_37_loai_dan.png'
    included_art = art.is_file()
    if included_art:
        doc.add_page_break(); doc.add_heading('Phụ lục — Bảng minh họa 37 concept', 1)
        doc.add_paragraph('Minh họa tạo bằng AI, phục vụ định hướng hình ảnh. Đối chiếu số hình với phần B; không phải sprite đã cắt hoặc asset đã kiểm thử trong Unity.')
        picture(doc, art, maxw=6.2, maxh=8.3)
    doc.add_page_break(); doc.add_heading('Gợi ý đưa vào game hiện tại', 1)
    doc.add_paragraph('Ưu tiên thử mật ong níu chân, hạt gai xuyên giáp, nho chuyền cụm, hạt dây leo và đậu tụ điện. Chúng bổ sung vùng làm chậm, xuyên mục tiêu, nảy chuyền, trói và tích điện; tránh triển khai tất cả cùng lúc trước khi cân bằng.')
    doc.add_paragraph('Mỗi loại cần projectile/pool riêng hoặc cấu hình rõ ràng; thêm xử lý các cơ chế mới như kéo, trói và đánh dấu. Quy định số lần trúng mỗi zombie, thời gian tồn tại, giới hạn hạt và xử lý khi trả object về pool. Các chỉ số trong phần B chỉ là điểm bắt đầu, không phải chỉ số đã có trong project.')
    doc.add_heading('Nguồn và tệp đi kèm', 1)
    for title, url in [('Danh mục đã tải ảnh', SOURCE), ('Danh sách nhóm projectile bổ sung', BASE+'/wiki/Template:Projectiles'), ('Tra cứu đạn bắn cầu vồng', BASE+'/wiki/Lobbed_shots')]:
        p=doc.add_paragraph(); hyperlink(p,title,url)
    doc.add_paragraph('Ảnh web: thư mục anh_web. Nhật ký tải và link từng ảnh: nguon_anh_web.json. Bảng concept và prompt (nếu tạo thành công): concept_37_loai_dan.png và concept_prompt.txt.')
    doc.add_heading('Đối chiếu với dự án Unity hiện tại', 1)
    doc.add_paragraph('PoolKey trong Assets/Game/Scripts/Pool/PoolManager.cs có 13 khóa đạn: PeaProjectile, SnowpeaProjectile, FirepeaProjectile, GoopeaProjectile, CornProjectile, ButterProjectile, CabbageProjectile, MelonProjectile, WintermelonProjectile, PepperProjectile, CherryPeaProjectile, CherryPeashooterProjectile và CherryGatlingProjectile. Mười loại đầu đăng ký qua prefab; ba khóa cherry đăng ký lúc chạy. Đây là bảng đối chiếu bổ sung, không cộng vào 91 mục ở trên để tránh tính trùng.')
    doc.add_paragraph('FrostfirePea dùng xen kẽ FirepeaProjectile và SnowpeaProjectile; Repeater, Splitpea và các gatling thay đổi cách bắn, không nhất thiết tạo một loại đạn riêng. Các ảnh zombie trong thư mục ZombieSprites là ảnh nhân vật, không được tính là ảnh đạn.')
    output = OUT / f'DANH_MUC_{total}_DAN_WEB_VA_SANG_TAO.docx'
    doc.save(output)
    with ZipFile(output) as z:
        assert z.testzip() is None
    check = Document(output)
    assert len([p for p in check.paragraphs if p.style.name == 'Heading 2']) == total
    assert len(check.inline_shapes) == sum('image' in row for row in rows) + int(included_art)
    (OUT/'y_tuong_moi.json').write_text(json.dumps(ideas, ensure_ascii=False, indent=2),encoding='utf-8')
    print(f'Created {output}; {total} entries; {len(check.inline_shapes)} embedded images', flush=True)

if __name__ == '__main__':
    import sys
    if '--cached' in sys.argv or '--retry' in sys.argv:
        records = json.loads((OUT / 'nguon_anh_web.json').read_text(encoding='utf-8'))
    else:
        records = collect()
    if '--retry' in sys.argv:
        session = requests.Session()
        session.headers['User-Agent'] = 'BotanicalProjectileReference/1.0 (personal reference document; low rate downloads)'
        for record in records:
            if 'image' in record:
                continue
            for attempt in range(4):
                response = session.get(record['image_url'], timeout=35)
                if response.status_code == 429:
                    delay = min(60, max(5, int(response.headers.get('Retry-After', '30'))))
                    print(f'Rate limit: waiting {delay}s', flush=True)
                    time.sleep(delay)
                    continue
                if response.status_code != 200:
                    print(f"Failed {record['id']}: HTTP {response.status_code}", flush=True)
                    break
                dest = WEB / f"{record['id']:02d}.png"
                dest.write_bytes(response.content)
                with Image.open(dest) as im:
                    im.load(); im.convert('RGBA').save(dest)
                record['image'] = dest.relative_to(OUT).as_posix()
                record['download_url'] = record['image_url']
                record.pop('error', None)
                print(f"Downloaded {record['id']}/54", flush=True)
                break
            (OUT / 'nguon_anh_web.json').write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding='utf-8')
            time.sleep(2.5)
    build(records)
