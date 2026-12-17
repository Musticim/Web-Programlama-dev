// Hizmet, tarih ve hekim seçimine göre uygun randevu saatlerini getirir
(function () {
    const hizmetEl = document.getElementById('HizmetId');
    const tarihEl = document.getElementById('SecilenTarih');
    const vetEl = document.getElementById('VeterinerId');
    const tarihSaatEl = document.getElementById('TarihSaat');
    const kutu = document.getElementById('uygunSaatKutusu');
    if (!hizmetEl || !tarihEl || !vetEl || !tarihSaatEl || !kutu) return;

    const haricRandevuId = kutu.dataset.haricRandevuId || '';

    function seciliSaatiGetir() {
        const val = tarihSaatEl.value || '';
        const parcalar = val.split('T');
        if (parcalar.length !== 2) return null;
        return { tarih: parcalar[0], saat: parcalar[1].slice(0, 5) };
    }

    async function saatleriYukle() {
        const hizmetId = hizmetEl.value;
        const tarih = tarihEl.value;
        const seciliVetId = vetEl.value;

        if (!hizmetId || !tarih) {
            kutu.innerHTML = '<div class="text-muted">Uygun saatleri görmek için soldan hizmet ve tarih seçin.</div>';
            return;
        }

        kutu.innerHTML = '<div class="text-muted">Uygun saatler kontrol ediliyor...</div>';
        try {
            let url = `/Randevu/UygunSaatler?hizmetId=${encodeURIComponent(hizmetId)}&tarih=${encodeURIComponent(tarih)}`;
            if (seciliVetId) {
                url += `&veterinerId=${encodeURIComponent(seciliVetId)}`;
            }
            if (haricRandevuId) {
                url += `&haricRandevuId=${encodeURIComponent(haricRandevuId)}`;
            }

            const resp = await fetch(url);
            if (!resp.ok) {
                const err = await resp.json().catch(() => ({}));
                kutu.innerHTML = '';
                const uyari = document.createElement('div');
                uyari.className = 'alert alert-warning mb-0';
                uyari.textContent = err.hata || 'Saatler getirilemedi.';
                kutu.appendChild(uyari);
                return;
            }

            const liste = await resp.json();
            if (!liste.length) {
                const mesaj = seciliVetId
                    ? 'Seçilen veteriner hekim bu hizmet veya tarihte uygun değil. Başka bir hekim veya "Tüm Uygun Hekimler" seçebilirsiniz.'
                    : 'Seçilen gün ve hizmet için uygun hekim/saat bulunamadı.';
                kutu.innerHTML = '';
                const bilgi = document.createElement('div');
                bilgi.className = 'alert alert-info mb-0';
                bilgi.textContent = mesaj;
                kutu.appendChild(bilgi);
                return;
            }

            const mevcutSecim = seciliSaatiGetir();
            kutu.innerHTML = '';

            liste.forEach(item => {
                const kart = document.createElement('div');
                kart.className = 'mb-3 pb-3 border-bottom';

                const baslik = document.createElement('div');
                baslik.className = 'fw-semibold mb-2';
                baslik.textContent = `${item.veterinerAdSoyad} (${item.uzmanlikAlani})`;
                kart.appendChild(baslik);

                const wrap = document.createElement('div');
                wrap.className = 'd-flex flex-wrap gap-2';

                item.bosSaatler.forEach(saat => {
                    const btn = document.createElement('button');
                    btn.type = 'button';
                    btn.className = 'vk-slot-btn';
                    btn.textContent = saat;

                    const vetEslesiyor = !seciliVetId || Number(seciliVetId) === item.veterinerId;
                    if (mevcutSecim && mevcutSecim.tarih === tarih && mevcutSecim.saat === saat && vetEslesiyor) {
                        btn.classList.add('active');
                    }

                    btn.addEventListener('click', () => {
                        kutu.querySelectorAll('.vk-slot-btn').forEach(b => b.classList.remove('active'));
                        btn.classList.add('active');
                        vetEl.value = String(item.veterinerId);
                        tarihSaatEl.value = `${tarih}T${saat}`;
                    });

                    wrap.appendChild(btn);
                });

                kart.appendChild(wrap);
                kutu.appendChild(kart);
            });
        } catch {
            kutu.innerHTML = '<div class="text-danger">Saatler yüklenirken bir hata oluştu.</div>';
        }
    }

    hizmetEl.addEventListener('change', saatleriYukle);
    tarihEl.addEventListener('change', function () {
        if (tarihEl.value) {
            const mevcut = seciliSaatiGetir();
            const saat = (mevcut && mevcut.saat) ? mevcut.saat : '09:00';
            tarihSaatEl.value = `${tarihEl.value}T${saat}`;
        }
        saatleriYukle();
    });
    tarihSaatEl.addEventListener('change', function () {
        const secili = seciliSaatiGetir();
        if (secili && secili.tarih && secili.tarih !== tarihEl.value) {
            tarihEl.value = secili.tarih;
            saatleriYukle();
        }
    });
    vetEl.addEventListener('change', saatleriYukle);

    if (hizmetEl.value && tarihEl.value) {
        saatleriYukle();
    }
})();
