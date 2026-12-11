(function () {
    const formatTL = new Intl.NumberFormat('tr-TR', {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2
    });

    function basHarfler(adSoyad) {
        const parcalar = (adSoyad || '')
            .split(/\s+/)
            .filter(p => p && p.toLowerCase() !== 'dr.')
            .slice(0, 2)
            .map(p => p[0].toLocaleUpperCase('tr-TR'));
        return parcalar.join('') || 'VH';
    }

    // 1. Ana Sayfa: /api/veterinerler ile canli hekim filtreleme
    const hizmetFiltre = document.getElementById('apiHizmetFiltre');
    const uzmanlikAra = document.getElementById('apiUzmanlikAra');
    const temizleBtn = document.getElementById('apiHekimTemizle');
    const kartListesi = document.getElementById('hekimKartListesi');

    if (hizmetFiltre && uzmanlikAra && kartListesi) {
        let zamanlayici = null;

        async function veterinerleriGetir() {
            const params = new URLSearchParams();
            if (hizmetFiltre.value) params.set('hizmetId', hizmetFiltre.value);
            if (uzmanlikAra.value.trim()) params.set('uzmanlik', uzmanlikAra.value.trim());

            const query = params.toString();
            const url = query ? `/api/veterinerler?${query}` : '/api/veterinerler';

            try {
                const resp = await fetch(url);
                if (!resp.ok) return;
                const liste = await resp.json();

                kartListesi.innerHTML = '';
                if (!liste.length) {
                    const bos = document.createElement('div');
                    bos.className = 'col-12';
                    const kutu = document.createElement('div');
                    kutu.className = 'vk-card p-4 text-muted small';
                    kutu.textContent = 'Seçilen kriterlere uygun veteriner hekim bulunamadı.';
                    bos.appendChild(kutu);
                    kartListesi.appendChild(bos);
                    return;
                }

                liste.forEach(v => {
                    const col = document.createElement('div');
                    col.className = 'col-md-6 col-lg-4';

                    const card = document.createElement('div');
                    card.className = 'vk-card p-3 p-md-4 h-100 d-flex align-items-start gap-3';

                    const avatar = document.createElement('div');
                    avatar.className = 'vk-avatar';
                    avatar.textContent = basHarfler(v.adSoyad);

                    const icerik = document.createElement('div');

                    const adEl = document.createElement('h5');
                    adEl.className = 'font-serif fw-semibold mb-1';
                    adEl.textContent = v.adSoyad;

                    const uzmEl = document.createElement('div');
                    uzmEl.className = 'small fw-medium mb-2';
                    uzmEl.style.color = 'var(--vk-terra)';
                    uzmEl.textContent = v.uzmanlikAlani;

                    icerik.appendChild(adEl);
                    icerik.appendChild(uzmEl);

                    if (Array.isArray(v.hizmetler) && v.hizmetler.length) {
                        const hEl = document.createElement('div');
                        hEl.className = 'text-muted small';
                        hEl.textContent = v.hizmetler.join(' · ');
                        icerik.appendChild(hEl);
                    }

                    card.appendChild(avatar);
                    card.appendChild(icerik);
                    col.appendChild(card);
                    kartListesi.appendChild(col);
                });
            } catch {
                // Ağ hatasında sunucu tarafından gelen mevcut kartlar korunur
            }
        }

        hizmetFiltre.addEventListener('change', veterinerleriGetir);
        uzmanlikAra.addEventListener('input', () => {
            clearTimeout(zamanlayici);
            zamanlayici = setTimeout(veterinerleriGetir, 250);
        });
        if (temizleBtn) {
            temizleBtn.addEventListener('click', () => {
                hizmetFiltre.value = '';
                uzmanlikAra.value = '';
                veterinerleriGetir();
            });
        }
    }

    // 2. Admin Paneli: /api/raporlar/hizmet-ciro ile ciro özetini yenileme
    const yenileBtn = document.getElementById('ciroYenileBtn');
    const ciroGovde = document.getElementById('ciroTabloGovde');
    const ciroToplamRandevu = document.getElementById('ciroToplamRandevu');
    const ciroGenelToplam = document.getElementById('ciroGenelToplam');
    const ciroDurum = document.getElementById('ciroDurumMetni');

    if (yenileBtn && ciroGovde && ciroToplamRandevu && ciroGenelToplam) {
        yenileBtn.addEventListener('click', async () => {
            yenileBtn.disabled = true;
            if (ciroDurum) ciroDurum.textContent = 'Güncelleniyor...';

            try {
                const resp = await fetch('/api/raporlar/hizmet-ciro');
                if (!resp.ok) {
                    if (ciroDurum) ciroDurum.textContent = 'Veri alınamadı.';
                    return;
                }

                const rapor = await resp.json();
                ciroGovde.innerHTML = '';

                if (!rapor.hizmetler || !rapor.hizmetler.length) {
                    const tr = document.createElement('tr');
                    const td = document.createElement('td');
                    td.colSpan = 3;
                    td.className = 'text-muted small text-center py-3';
                    td.textContent = 'Onaylı veya tamamlanmış randevu bulunamadı.';
                    tr.appendChild(td);
                    ciroGovde.appendChild(tr);
                } else {
                    rapor.hizmetler.forEach(item => {
                        const tr = document.createElement('tr');

                        const adTd = document.createElement('td');
                        adTd.className = 'fw-semibold';
                        adTd.textContent = item.hizmetAdi;

                        const sayiTd = document.createElement('td');
                        sayiTd.className = 'text-center';
                        sayiTd.textContent = String(item.randevuSayisi);

                        const ciroTd = document.createElement('td');
                        ciroTd.className = 'text-end vk-price';
                        ciroTd.textContent = `${formatTL.format(item.toplamCiro)} TL`;

                        tr.appendChild(adTd);
                        tr.appendChild(sayiTd);
                        tr.appendChild(ciroTd);
                        ciroGovde.appendChild(tr);
                    });
                }

                ciroToplamRandevu.textContent = String(rapor.toplamRandevu ?? 0);
                ciroGenelToplam.textContent = `${formatTL.format(rapor.genelToplamCiro ?? 0)} TL`;

                if (ciroDurum) {
                    const simdi = new Date();
                    const saat = simdi.toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit', second: '2-digit' });
                    ciroDurum.textContent = `Güncellendi (${saat})`;
                }
            } catch {
                if (ciroDurum) ciroDurum.textContent = 'Bağlantı hatası.';
            } finally {
                yenileBtn.disabled = false;
            }
        });
    }
})();
