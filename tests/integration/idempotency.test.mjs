import assert from "node:assert/strict";
import { randomUUID } from "node:crypto";

const baseUrl = process.env.BASE_URL || "http://localhost:8080";
const payload = { customerId: 1, recipientId: 1, amount: 75.50 };
const key = randomUUID();

async function waitForApi() {
    for (let attempt = 0; attempt < 30; attempt++) {
        try {
            const response = await fetch(`${baseUrl}/health`);
            if (response.ok) return;
        } catch {
            // The application may still be starting.
        }
        await new Promise(resolve => setTimeout(resolve, 1000));
    }
    throw new Error("The API did not become healthy.");
}

async function createTransfer(body, requestKey) {
    const headers = { "Content-Type": "application/json" };
    if (requestKey !== undefined) headers["Idempotency-Key"] = requestKey;
    const response = await fetch(`${baseUrl}/transfers`, {
        method: "POST",
        headers,
        body: JSON.stringify(body)
    });
    return { status: response.status, replayed: response.headers.get("idempotency-replayed"), body: await response.json() };
}

await waitForApi();

// Concurrent requests must all refer to the same transfer.
const results = await Promise.all(
    Array.from({ length: 8 }, () => createTransfer(payload, key))
);
assert.ok(results.every(result => result.status === 201));
assert.equal(new Set(results.map(result => result.body.id)).size, 1);
assert.equal(results.filter(result => result.replayed === "true").length, 7);
assert.equal(results[0].body.fee, 2.27);

const transferId = results[0].body.id;
const conflict = await createTransfer({ ...payload, amount: 100 }, key);
assert.equal(conflict.status, 409);

// A replay returns the original creation response, even after cancellation.
const cancellation = await fetch(`${baseUrl}/transfers/${transferId}/cancel`, { method: "PATCH" });
assert.equal(cancellation.status, 200);
const replay = await createTransfer(payload, key);
assert.equal(replay.status, 201);
assert.equal(replay.replayed, "true");
assert.equal(replay.body.id, transferId);
assert.equal(replay.body.status, "PENDING");
const current = await (await fetch(`${baseUrl}/transfers/${transferId}`)).json();
assert.equal(current.status, "CANCELLED");

// Requests without a key remain independent.
const firstWithoutKey = await createTransfer(payload);
const secondWithoutKey = await createTransfer(payload);
assert.equal(firstWithoutKey.status, 201);
assert.equal(secondWithoutKey.status, 201);
assert.notEqual(firstWithoutKey.body.id, secondWithoutKey.body.id);

const tooLong = await createTransfer(payload, "x".repeat(101));
assert.equal(tooLong.status, 400);
console.log("Idempotency checks passed.");
