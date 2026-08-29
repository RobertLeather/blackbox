const dbName = process.env.MONGO_INITDB_DATABASE || 'bbapi';
const adminDb = db.getSiblingDB('admin');
const appDb = db.getSiblingDB(dbName);

appDb.usertable.drop();
appDb.createCollection('usertable');

appDb.usertable.insertMany([
  {
    firstName: 'Alice',
    lastName: 'Johnson',
    email: 'alice@example.com',
    isActive: true,
    createdAt: new Date()
  },
  {
    firstName: 'Bob',
    lastName: 'Smith',
    email: 'bob@example.com',
    isActive: true,
    createdAt: new Date()
  },
  {
    firstName: 'Charlie',
    lastName: 'Brown',
    email: 'charlie@example.com',
    isActive: false,
    createdAt: new Date()
  }
]);

appDb.usertable.createIndex({ email: 1 }, { unique: true });
