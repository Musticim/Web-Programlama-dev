(function () {
    const irkSozlugu = {
        'Kedi': [
            'Van Kedisi', 'Ankara Kedisi', 'Tekir', 'British Shorthair',
            'Scottish Fold', 'Siyam', 'İran Kedisi', 'Maine Coon',
            'Ragdoll', 'Bengal', 'Melez', 'Diğer'
        ],
        'Köpek': [
            'Golden Retriever', 'Labrador Retriever', 'Kangal',
            'Alman Çoban Köpeği', 'Poodle', 'Pomeranian',
            'French Bulldog', 'Pug', 'Beagle', 'Cocker Spaniel',
            'Husky', 'Rottweiler', 'Melez', 'Diğer'
        ],
        'Kuş': [
            'Muhabbet Kuşu', 'Sultan Papağanı', 'Kanarya',
            'Cennet Papağanı', 'Jakko Papağan', 'Sevda Papağanı', 'Diğer'
        ],
        'Tavşan': [
            'Hollanda Lop', 'Ankara Tavşanı', 'Cüce Tavşan',
            'Aslanbaş Tavşan', 'Yeni Zelanda', 'Diğer'
        ],
        'Hamster': [
            'Suriye Hamsterı', 'Cüce Hamster', 'Roborovski', 'Diğer'
        ],
        'Kaplumbağa': [
            'Kırmızı Yanaklı Su Kaplumbağası', 'Kara Kaplumbağası', 'Diğer'
        ],
        'Diğer': [
            'Belirtilmemiş', 'Melez', 'Diğer'
        ]
    };

    const turEl = document.getElementById('TurSecim');
    const irkEl = document.getElementById('IrkSecim');
    if (!turEl || !irkEl) return;

    function irklariDoldur(seciliIrk) {
        const tur = turEl.value;
        irkEl.innerHTML = '';

        const bos = document.createElement('option');
        bos.value = '';
        bos.textContent = tur ? 'Irk seçiniz...' : 'Önce tür seçiniz...';
        irkEl.appendChild(bos);

        const liste = irkSozlugu[tur] || (tur ? ['Belirtilmemiş', 'Diğer'] : []);
        const secenekler = [...liste];

        if (seciliIrk && !secenekler.includes(seciliIrk)) {
            secenekler.unshift(seciliIrk);
        }

        secenekler.forEach(irk => {
            const opt = document.createElement('option');
            opt.value = irk;
            opt.textContent = irk;
            if (seciliIrk && irk === seciliIrk) {
                opt.selected = true;
            }
            irkEl.appendChild(opt);
        });
    }

    const ilkIrk = irkEl.dataset.seciliIrk || '';
    irklariDoldur(ilkIrk);

    turEl.addEventListener('change', function () {
        irklariDoldur('');
    });
})();
