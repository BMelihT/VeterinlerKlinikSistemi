// TabiatVet Etkilesim Katmani:
// 1) Ust menunun altinda adim adim yuruyen altin-kehribar pati izi seridi
// 2) Asagi kaydirirken (scroll-reveal) yumusak acilan kartlar + okuma halkali yukari cik pati butonu
// 3) Sayfa gecis cubugu ve tiklama patisi mikro-animasyonlari
(function () {
    "use strict";

    var hareketAzaltildi = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    var patiSvgSablonu =
        '<svg viewBox="0 0 24 24" width="12" height="12" fill="currentColor" aria-hidden="true">' +
        '<circle cx="7.2" cy="8.2" r="2.1"/><circle cx="12" cy="6" r="2.2"/><circle cx="16.8" cy="8.2" r="2.1"/><circle cx="19.3" cy="12.2" r="1.7"/>' +
        '<path d="M12 11.2c-2.9 0-5.2 2.2-5.2 4.7 0 1.8 1.4 3.1 3.1 3.1.9 0 1.5-.3 2.1-.3s1.2.3 2.1.3c1.7 0 3.1-1.3 3.1-3.1 0-2.5-2.3-4.7-5.2-4.7z"/>' +
        "</svg>";

    // 1) Menuler arasi adim adim yuruyen pati izi seridi
    function patiYuruyusSeridiniBaslat() {
        var yol = document.getElementById("menuPatiYolu");
        var ustSarici = document.querySelector(".ust-bar-sarici");
        if (!yol || !ustSarici) return;

        var adimlar = [];
        var suAnkiAdim = -1;
        var hedefAdim = -1;
        var zamanlayici = null;
        var adimAraligiPx = 24;

        function hedefMerkezX(eleman) {
            if (!eleman) return 0;
            var yolKutu = yol.getBoundingClientRect();
            var elKutu = eleman.getBoundingClientRect();
            return Math.max(0, (elKutu.left - yolKutu.left) + (elKutu.width / 2));
        }

        function xKonumundanAdimIndeksi(x) {
            if (adimlar.length === 0) return -1;
            var enYakin = -1;
            for (var i = 0; i < adimlar.length; i++) {
                if (adimlar[i].x <= x + 6) {
                    enYakin = i;
                }
            }
            return enYakin;
        }

        function gorunumuGuncelle() {
            for (var i = 0; i < adimlar.length; i++) {
                var el = adimlar[i].el;
                if (i <= suAnkiAdim) {
                    el.classList.add("acik-adim");
                } else {
                    el.classList.remove("acik-adim");
                }

                if (i === suAnkiAdim && suAnkiAdim >= 0) {
                    el.classList.add("son-adim");
                } else {
                    el.classList.remove("son-adim");
                }
            }
        }

        function hedefeYuru(yeniHedefIndeks, anindaMi) {
            hedefAdim = Math.max(-1, Math.min(adimlar.length - 1, yeniHedefIndeks));

            if (anindaMi || hareketAzaltildi) {
                if (zamanlayici) {
                    clearInterval(zamanlayici);
                    zamanlayici = null;
                }
                suAnkiAdim = hedefAdim;
                gorunumuGuncelle();
                return;
            }

            if (zamanlayici) return;

            zamanlayici = setInterval(function () {
                if (suAnkiAdim === hedefAdim) {
                    clearInterval(zamanlayici);
                    zamanlayici = null;
                    return;
                }

                if (suAnkiAdim < hedefAdim) {
                    suAnkiAdim++;
                } else {
                    suAnkiAdim--;
                }
                gorunumuGuncelle();
            }, 24);
        }

        function adimlariOlustur() {
            yol.innerHTML = "";
            adimlar = [];

            if (window.innerWidth < 992) return;

            var yolKutu = yol.getBoundingClientRect();
            if (yolKutu.width <= 0) return;

            var hedefler = ustSarici.querySelectorAll(".menu-iz-hedefi");
            if (!hedefler.length) return;

            var ilkKutu = hedefler[0].getBoundingClientRect();
            var baslangicX = Math.max(12, (ilkKutu.left - yolKutu.left) - 10);
            var bitisX = yolKutu.width - 10;

            var sayac = 0;
            for (var x = baslangicX; x <= bitisX; x += adimAraligiPx) {
                var span = document.createElement("span");
                span.className = "yuruyen-pati-adimi";
                var ustOffset = (sayac % 2 === 0) ? 2 : 6;
                var aci = (sayac % 2 === 0) ? 80 : 100;
                span.style.left = x + "px";
                span.style.top = ustOffset + "px";
                span.style.setProperty("--adim-aci", aci + "deg");
                span.innerHTML = patiSvgSablonu;

                yol.appendChild(span);
                adimlar.push({ x: x, el: span });
                sayac++;
            }

            var aktifHedef = ustSarici.querySelector(".aktif-iz-hedefi") || hedefler[0];
            suAnkiAdim = -1;
            hedefeYuru(xKonumundanAdimIndeksi(hedefMerkezX(aktifHedef)), false);
        }

        var hedefler = ustSarici.querySelectorAll(".menu-iz-hedefi");
        hedefler.forEach(function (hedef) {
            hedef.addEventListener("mouseenter", function () {
                if (window.innerWidth < 992) return;
                var x = hedefMerkezX(hedef);
                hedefeYuru(xKonumundanAdimIndeksi(x), false);
            });
        });

        ustSarici.addEventListener("mouseleave", function () {
            if (window.innerWidth < 992) return;
            var aktifHedef = ustSarici.querySelector(".aktif-iz-hedefi") || hedefler[0];
            if (aktifHedef) {
                hedefeYuru(xKonumundanAdimIndeksi(hedefMerkezX(aktifHedef)), false);
            }
        });

        adimlariOlustur();

        var boyutZamanlayici = null;
        window.addEventListener("resize", function () {
            clearTimeout(boyutZamanlayici);
            boyutZamanlayici = setTimeout(adimlariOlustur, 150);
        });
    }

    // 2) Asagi kaydirirken (scroll-reveal) kartlarin kademeli belirmesi + okuma halkali yukari cik patisi
    function kaydirmaAnimasyonlariniBaslat() {
        var hedefler = document.querySelectorAll(
            ".habitat-karti, .vitrin-karti, .ozellik-karti, .randevu-takvim-karti, .filtre-karti, .randevu-adim-karti"
        );

        if (!hareketAzaltildi && "IntersectionObserver" in window) {
            var gozlemci = new IntersectionObserver(function (girisler) {
                girisler.forEach(function (giris) {
                    if (giris.isIntersecting) {
                        giris.target.classList.add("gorundu");
                        gozlemci.unobserve(giris.target);
                    }
                });
            }, { threshold: 0.08, rootMargin: "0px 0px -24px 0px" });

            hedefler.forEach(function (el, indeks) {
                el.classList.add("kaydir-goster");
                el.style.transitionDelay = ((indeks % 4) * 55) + "ms";
                gozlemci.observe(el);
            });
        }

        var yukariBtn = document.getElementById("yukariPatiButonu");
        var halka = document.getElementById("kaydirmaHalkasi");
        var cevre = 125.6;

        if (!yukariBtn) return;

        function kaydirmaDurumuGuncelle() {
            var kaydirmaY = window.scrollY || window.pageYOffset;
            var toplamBoy = document.documentElement.scrollHeight - window.innerHeight;

            if (kaydirmaY > 240) {
                yukariBtn.classList.add("gorunur");
            } else {
                yukariBtn.classList.remove("gorunur");
            }

            if (halka && toplamBoy > 0) {
                var oran = Math.min(1, Math.max(0, kaydirmaY / toplamBoy));
                halka.style.strokeDashoffset = (cevre - (oran * cevre)).toFixed(1);
            }
        }

        window.addEventListener("scroll", kaydirmaDurumuGuncelle, { passive: true });
        kaydirmaDurumuGuncelle();

        yukariBtn.addEventListener("click", function () {
            window.scrollTo({ top: 0, behavior: "smooth" });
        });
    }

    // 3) Her fare tiklamasinda havaya hafifce suzulen pati efekti
    function miniPatiOlustur(x, y, acikRenkMi) {
        if (hareketAzaltildi) return;

        var pati = document.createElement("span");
        pati.className = "tiklama-patisi";
        var sapmaX = Math.round((Math.random() - 0.5) * 28);
        var aci = Math.round((Math.random() - 0.5) * 36);
        var boyut = 14 + Math.round(Math.random() * 4);

        pati.style.left = x + "px";
        pati.style.top = y + "px";
        pati.style.setProperty("--pati-x", sapmaX + "px");
        pati.style.setProperty("--pati-aci", aci + "deg");
        if (acikRenkMi) {
            pati.style.color = "#f6a23a";
        }

        pati.innerHTML =
            '<svg viewBox="0 0 24 24" width="' + boyut + '" height="' + boyut + '" fill="currentColor" aria-hidden="true">' +
            '<circle cx="7.5" cy="8" r="2"/><circle cx="12" cy="6" r="2.1"/><circle cx="16.5" cy="8" r="2"/><circle cx="19" cy="12" r="1.6"/>' +
            '<path d="M12 11c-2.8 0-5 2.1-5 4.6 0 1.7 1.3 3 3 3 .9 0 1.4-.3 2-.3s1.1.3 2 .3c1.7 0 3-1.3 3-3 0-2.5-2.2-4.6-5-4.6z"/>' +
            "</svg>";

        document.body.appendChild(pati);
        setTimeout(function () {
            if (pati.parentNode) pati.parentNode.removeChild(pati);
        }, 720);
    }

    // 4) Sayfa gecislerinde en ustteki pati yukleme cubugu + her tiklamada pati ucus efekti
    function sayfaGecisleriniBaslat() {
        var cubuk = document.getElementById("patiGecisCubugu");

        document.addEventListener("pointerdown", function (olay) {
            if (olay.button !== 0) return;
            var koyuZeminMi = Boolean(olay.target.closest(".ust-bar-sarici, .doga-sahne-bolumu, .randevu-ozet-bileti, .habitat-karti, .yukari-pati-butonu"));
            miniPatiOlustur(olay.clientX, olay.clientY, koyuZeminMi);
        });

        document.addEventListener("click", function (olay) {
            var link = olay.target.closest("a[href]");
            if (!cubuk || !link) return;

            var href = link.getAttribute("href") || "";
            if (
                olay.ctrlKey || olay.metaKey || olay.shiftKey ||
                link.target === "_blank" ||
                link.hasAttribute("data-bs-toggle") ||
                href.startsWith("#") ||
                href.startsWith("javascript:")
            ) {
                return;
            }

            cubuk.classList.add("aktif");
            cubuk.style.width = "74%";
        });

        window.addEventListener("pageshow", function () {
            if (!cubuk) return;
            cubuk.style.width = "100%";
            setTimeout(function () {
                cubuk.classList.remove("aktif");
                cubuk.style.width = "0%";
            }, 180);
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        patiYuruyusSeridiniBaslat();
        kaydirmaAnimasyonlariniBaslat();
        sayfaGecisleriniBaslat();
    });
})();
