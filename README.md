# Bilgisayarla Görme

## Amaç

Bu proje, temel görüntü işleme ve kümeleme işlemlerini Windows Forms arayüzü üzerinden uygulamalı olarak göstermek amacıyla hazırlanmıştır. Uygulama, seçilen bir görüntü üzerinde farklı işlem adımlarının sonucunu görsel olarak incelemeyi sağlar.

## Çalışma Biçimi

Kullanıcı arayüzden bir görüntü seçer ve uygulanacak işlemi belirler. Uygulama gri tonlama, Y bileşenine dönüştürme, histogram çıkarma, K-means tabanlı kümeleme ve kenar bulma işlemlerini destekler. İşlem sonucu ikinci görüntü alanında, histogram ve küme bilgileri ise ilgili arayüz alanlarında gösterilir.

## Örnek Görseller

`ornek-resimler` klasörü, uygulamayı denemek için kullanılabilecek örnek görüntüleri içerir. Bu görseller uygulama koduna gömülü değildir; kullanıcı görüntü yükleme ekranından bu klasördeki dosyalardan birini seçerek işlem yapabilir.

## Kullanım

`BilgisayarlaGörme.sln` dosyası Visual Studio ile açılır. Uygulama çalıştırıldıktan sonra resim yükleme düğmesiyle bir görüntü seçilir, işlem türü belirlenir ve uygula düğmesiyle sonuç görüntülenir.
