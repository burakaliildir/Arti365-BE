# Arti365 - Backend

## Gereksinimler

- Docker ve Docker Compose (v2)

## Docker Compose ile Kurulum

Projeyi Docker üzerinden başlatmak için:

   ```
   docker compose up -d --build
   ```

## Mimari

Tek bir Web API projesi içerisinde klasörleme uygulanarak katmanlı mimariye benzetilmiştir.

- MediatR ile command/query pattern'ini kullanır.
- FluentValidation ile request içeriğindeki değerlere validasyon uygulamaktadır. ValidationBehavior ile reflection kullanılarak proje içindeki validatorleri otomatik tespit etmektedir ve bu sayede controller'da request ile validator'ün kodlarla eşleştirilmesi gerekmemektedir.
- Tüm controller'lara `BaseController` aracılığıyla rate limiting uygulanır.
- `Job` entity'si ile job kayıtlarının yönetimi standartlaştırıldı.
- `IJobRepository` üzerinde veri katmanı ihtiyaçları belirlendi. `InMemoryJobRepository` ile bağlanarak in-memory yöntemiyle ConcurrentDictionary (multi-thread işlemlerde otomatik lock) içerisinde veriler depolandı.
- `RabbitMqJobQueuePublisher` ile joblar `jobs.exchange` adlı exchange'e gönderilir. `JobQueueBackgroundService` aynı exchange üzerinden mesajları işler. İş kaydının durumunu günceller ve hata verirse mesajı yeniden kuyruğa alır. RabbitMQ bağlantı detayları (`Host`, `Port`, `VirtualHost`, `PrefetchCount`, vb.) `RabbitMqOptions` üzerinden projeye dahil edilmektedir.
- İş durumu değişiklikleri `JobStatusNotifier` ile SignalR `JobsHub` üzerinden yayınlanır. `JobsHub` için de HTTP isteklerinde olduğu gibi API Key gerekmektedir. Bağlantı `/hubs/jobs?api_key=<key>` adresinden yapılır.
- Authorization için `ApiKeyAuthorizationHandler` kullanılmaktadır. Header veya query string'den gelen değere bakar ve `appsettings.json`'daki `BASIC_AUTH_API_KEY` değeriyle karşılaştırır. API Key hatalıysa veya hiç gönderilmediyse 401 döner.
- CORS ayarı (`http://localhost:5173`, `https://localhost:5173`) adresleri üzerinden yetkilendirildi. FE tarafı da docker üzerinden ayağa kaldırıldığında varsayılan olarak izin verilmiş olacaktır. 

## HTTP API Dokümantasyonu

Swagger UI için `docker-compose.yml` dosyası ile ayağa kaldırdıktan sonra `http://localhost:8080/swagger/index.html` adresi kullanlabilir.

### Job Create Request-Response

- Endpoint: `POST /api/jobs`

Request Örneği:

```
curl --location 'http://localhost:8080/api/jobs' \
--header 'x-api-key: arti365-basic-auth-api-key' \
--header 'Content-Type: application/json' \
--data '{
    "title": "Test Postman"
}'
```

Başarılı Response:

```
{
    "success": true,
    "code": 1000,
    "httpStatusCode": 202,
    "message": "Başarılı.",
    "data": {
        "jobId": "1120ba77-d8f5-45af-9e40-a0448c3a4613"
    }
}
```

Başarılı işlem akışını gösteren örnek:

![Job oluşturma başarılı akışı](docs/Create%20-%20Done.gif)

Başarısız işlem akışını gösteren örnek:

![Job oluşturma başarısız akışı](docs/Create%20-%20Failed.gif)

---

### Job Find By Id Request-Response

- Endpoint: `GET /api/jobs/{id}`

Request Örneği:

```
curl --location 'http://localhost:8080/api/jobs/febb9859-5a27-4a2a-8452-c747b7ae2991' \
--header 'x-api-key: arti365-basic-auth-api-key'
```

Başarılı (done) Response:

```
{
    "success": true,
    "code": 1010,
    "httpStatusCode": 200,
    "message": "Başarılı.",
    "data": {
        "id": "febb9859-5a27-4a2a-8452-c747b7ae2991",
        "title": "test",
        "status": "done",
        "createdAt": "2025-09-28T14:04:23.648831Z"
    }
}
```


Başarılı (failed) Response:

```
{
    "success": true,
    "code": 1010,
    "httpStatusCode": 200,
    "message": "Başarılı.",
    "data": {
        "id": "d28fb09c-3a39-499f-8d9a-b59df294c5be",
        "title": "test",
        "status": "failed",
        "createdAt": "2025-09-28T13:42:16.6400724Z"
    }
}
```
