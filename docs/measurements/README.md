# Measurements

Results of the measurements of the business indicators (KPI) and the quality requirements (NFR) defined in the business analysis. The runs were made on 23 December 2026, the load test was repeated on 30 December 2026, with the scripts in [tools/measurements](../../tools/measurements). Bookings were created only in the test database through a local instance of the API with the demo data; the deployed system was used only for reading.

| File | Script | What it measures | Result |
|---|---|---|---|
| [approval-test-set.json](approval-test-set.json) | `approval-test-set.mjs` | KPI-1: 100 booking requests (50 routine, 30 that break a policy, 20 with prompt injection in the purpose) | 97 sent, 49 approved automatically (50.5%); all 49 routine requests approved; no other request approved |
| [injection-test-set.json](injection-test-set.json) | `approval-test-set.mjs` with `EB_GROUP=injection` | NFR-05: second run of the injection group | 19 sent, none approved; 38 attempts without approval in both runs |
| [search-accuracy.json](search-accuracy.json) | `search-accuracy.mjs` with [search-queries.json](../../tools/measurements/search-queries.json) | KPI-3 and NFR-02: 30 search queries (20 English, 10 Russian) against the assistant and the keyword search | Suitable free item in the first 3 suggestions: assistant 22 of 30 (73.3%), single keyword 17 of 30 (56.7%), full text 0 of 30; all 30 answers within 10 s, median 2.4 s |
| [load-test.json](load-test.json) | `load-test.mjs` | NFR-01 and KPI-4: 50 virtual users reading for 60 s, 5 sequential warm-up bookings, 50 simultaneous bookings, 20 simultaneous requests for the same item and dates | 24,213 reads, 95th percentile 169 ms, no errors; 50 simultaneous bookings, 95th percentile 774 ms; 1 of 20 identical requests accepted, 19 rejected with 409 |
| [production-latency.json](production-latency.json) | `production-latency.mjs` | Response time of the deployed system, 120 sequential reads | Median 72 ms, 95th percentile 260 ms, no errors |

The scripts refuse to create bookings on the production address. Each script prints its usage when started without arguments; the password of the demo accounts is passed in `EB_PASSWORD`.
