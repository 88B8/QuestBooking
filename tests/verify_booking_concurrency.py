"""Exercise booking races against a disposable QuestBooking API and PostgreSQL."""

import concurrent.futures
import datetime
import json
import os
import time
import urllib.error
import urllib.request
import uuid


BASE_URL = os.environ.get("QUESTBOOKING_TEST_URL", "http://127.0.0.1:53129").rstrip("/") + "/api/v1"


def send(method, route, expected, *, body=None, token=None, etag=None):
    headers = {}
    if token:
        headers["Authorization"] = "Bearer " + token
    if etag:
        headers["If-Match"] = etag
    data = None
    if body is not None:
        data = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"

    request = urllib.request.Request(BASE_URL + route, data, headers, method=method)
    try:
        response = urllib.request.urlopen(request, timeout=15)
    except urllib.error.HTTPError as error:
        response = error
    with response:
        payload = response.read()
        result = json.loads(payload) if payload else None
        if response.status not in expected:
            code = result.get("code") if isinstance(result, dict) else None
            raise AssertionError(f"{method} {route}: status {response.status}, code {code}")
        return response.status, result, response.headers


def login(username, password):
    _, result, _ = send("POST", "/auth/login", (200,), body={"login": username, "password": password})
    return result["accessToken"]


def client():
    username = "client-" + uuid.uuid4().hex
    password = uuid.uuid4().hex
    send("POST", "/auth/register", (201,), body={
        "login": username, "password": password, "fullName": "Integration test client"
    })
    return login(username, password)


def run_together(first, second):
    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
        calls = [pool.submit(first), pool.submit(second)]
        return [call.result() for call in calls]


def future(hours):
    value = datetime.datetime.now(datetime.timezone.utc) + datetime.timedelta(hours=hours)
    return value.strftime("%Y-%m-%dT%H:%M:%SZ")


def verify():
    admin = login(os.environ["QUESTBOOKING_TEST_ADMIN_LOGIN"], os.environ["QUESTBOOKING_TEST_ADMIN_PASSWORD"])
    clients = [client(), client()]
    _, difficulty, _ = send("GET", "/difficulties?limit=1", (200,))
    _, location, _ = send("POST", "/admin/locations", (201,), token=admin, body={
        "name": "Concurrency verification", "city": "Test City", "address": "Test Address"
    })
    _, quest, _ = send("POST", "/admin/quests", (201,), token=admin, body={
        "locationId": location["id"], "difficultyId": difficulty["items"][0]["id"],
        "title": "Concurrency verification", "durationMinutes": 45, "minPlayers": 2, "maxPlayers": 6,
        "genreIds": []
    })
    quest_id = quest["id"]

    def session(hours):
        return send("POST", "/admin/sessions", (201,), token=admin,
                    body={"questId": quest_id, "startsAt": future(hours), "priceKopecks": "12345"})

    _, listed, _ = session(2)
    session_id = listed["id"]
    session_filter = "/admin/bookings?status=confirmed&sessionId=" + session_id
    requests = [{"id": str(uuid.uuid4()), "sessionId": session_id, "playerCount": 2} for _ in clients]

    results = run_together(
        lambda: send("POST", "/bookings", (201, 409), token=clients[0], body=requests[0]),
        lambda: send("POST", "/bookings", (201, 409), token=clients[1], body=requests[1]),
    )
    assert sorted(result[0] for result in results) == [201, 409]
    winner = next(i for i, result in enumerate(results) if result[0] == 201)
    loser = 1 - winner
    assert results[loser][1]["code"] == "session_already_booked"
    result = results[winner][1]
    assert result["totalPrice"] == "12345" and result["status"] == "confirmed"

    resource = "/bookings/" + result["id"]
    _, missing, _ = send("GET", resource, (404,), token=clients[loser])
    assert missing["code"] == "not_found"
    _, repeated, _ = send("POST", "/bookings", (200,), token=clients[winner], body=requests[winner])
    assert repeated == result

    _, cancelled, _ = send("POST", resource + "/cancel", (200,), token=clients[winner])
    assert cancelled["status"] == "cancelled"
    retry = dict(requests[loser], id=str(uuid.uuid4()))
    first, second = run_together(
        lambda: send("POST", "/bookings", (200, 201), token=clients[loser], body=retry),
        lambda: send("POST", "/bookings", (200, 201), token=clients[loser], body=retry),
    )
    assert sorted([first[0], second[0]]) == [200, 201]
    assert first[1] == second[1]
    _, bookings, _ = send("GET", session_filter, (200,), token=admin)
    assert bookings["items"] == [first[1]]

    _, pricing, headers = session(3)
    write = {"id": str(uuid.uuid4()), "sessionId": pricing["id"], "playerCount": 2}
    path = "/admin/sessions/" + pricing["id"]
    booking, update = run_together(
        lambda: send("POST", "/bookings", (201,), token=clients[0], body=write),
        lambda: send("PUT", path, (200,), token=admin, etag=headers["ETag"],
                     body={"priceKopecks": "54321", "isOpen": True}),
    )
    assert update[1]["priceKopecks"] == "54321"
    assert booking[1]["totalPrice"] in {"12345", "54321"}
    _, pricing_retry, _ = send("POST", "/bookings", (200,), token=clients[0], body=write)
    assert pricing_retry == booking[1]

    _, closing, headers = session(4)
    write = {"id": str(uuid.uuid4()), "sessionId": closing["id"], "playerCount": 2}
    path = "/admin/sessions/" + closing["id"]
    booking, closed = run_together(
        lambda: send("POST", "/bookings", (201, 409), token=clients[0], body=write),
        lambda: send("PUT", path, (200,), token=admin, etag=headers["ETag"],
                     body={"priceKopecks": "12345", "isOpen": False}),
    )
    assert not closed[1]["isOpen"]
    if booking[0] == 409:
        assert booking[1]["code"] == "session_not_available"
    else:
        _, after_close, _ = send("POST", "/bookings", (200,), token=clients[0], body=write)
        assert after_close == booking[1]

    _, archiving, headers = session(5)
    write = {"id": str(uuid.uuid4()), "sessionId": archiving["id"], "playerCount": 2}
    path = "/admin/sessions/" + archiving["id"]
    booking, archived = run_together(
        lambda: send("POST", "/bookings", (201, 404), token=clients[0], body=write),
        lambda: send("DELETE", path, (204, 409), token=admin, etag=headers["ETag"]),
    )
    assert (booking[0], archived[0]) in {(201, 409), (404, 204)}
    if booking[0] == 201:
        assert archived[1]["code"] == "resource_in_use"

    starts = datetime.datetime.now(datetime.timezone.utc).replace(microsecond=0) + datetime.timedelta(seconds=6)
    _, ending, _ = send("POST", "/admin/sessions", (201,), token=admin, body={
        "questId": quest_id, "startsAt": starts.strftime("%Y-%m-%dT%H:%M:%SZ"), "priceKopecks": "12345"
    })
    write = {"id": str(uuid.uuid4()), "sessionId": ending["id"], "playerCount": 2}
    send("POST", "/bookings", (201,), token=clients[0], body=write)
    path = "/admin/bookings/" + write["id"]
    _, early, _ = send("POST", path + "/complete", (409,), token=admin)
    assert early["code"] == "booking_status_conflict"
    time.sleep(max(0, (starts - datetime.datetime.now(datetime.timezone.utc)).total_seconds()) + 0.2)
    cancelled, completed = run_together(
        lambda: send("POST", path + "/cancel", (200, 409), token=admin),
        lambda: send("POST", path + "/complete", (200, 409), token=admin),
    )
    assert sorted([cancelled[0], completed[0]]) == [200, 409]
    outcome = "cancelled" if cancelled[0] == 200 else "completed"
    _, current, _ = send("GET", path, (200,), token=admin)
    assert current["status"] == outcome
    assert bool(current["completedAt"]) == (outcome == "completed")

    print("Booking competition, identical retries, price, closing, archive, and transition races passed.")


if __name__ == "__main__":
    verify()
