Feature: Players

  # The movement packet has the position on the planet and in the universe; in space only the latter.
  @fix:e66f1c78
  Scenario Outline: PL01 others see a player move across planets, stars and space
    Given a new game with host and client A
    And the mecha can warp
    And <actor> loads 5 Space warpers into the mecha
    And <observer> is at <where>
    And <actor> stands 30 m east
    Then every peer sees <actor> where it is
    When <actor> flies to another planet
    Then every peer sees <actor> where it is
    When <actor> flies to another star
    Then every peer sees <actor> where it is
    When <actor> flies to deep space
    Then every peer sees <actor> where it is
    When <actor> flies to the home planet
    Then every peer sees <actor> where it is
    And no peer logged an error

    Examples:
      | actor    | observer | where            |
      | host     | client A | the home planet  |
      | host     | client A | another planet   |
      | client A | host     | the home planet  |
      | client A | host     | another planet   |

  # What the game logic reads for enemies and skills: the universe position of a player on a planet the observer is not on.
  Scenario Outline: PL01 the game logic holds a player on another planet where it is
    Given a new game with host and client A
    And the mecha can warp
    And <observer> is at the home planet
    When <actor> flies to another planet
    Then the game logic of every peer holds <actor> where it is in the universe

    Examples:
      | actor    | observer |
      | host     | client A |
      | client A | host     |

  # The warper is taken once at the start, not while the warp goes on or ends.
  @fix:155b7105
  Scenario Outline: PL03 warp between stars consumes one warper
    Given a new game with host and client A
    And the mecha can warp
    And <actor> loads 2 Space warpers into the mecha
    And <observer> is at <where>
    And <actor> has flown to its orbit
    When <actor> starts warping toward another star
    Then every peer sees <actor> warping
    And <actor> used 1 Space warper
    And no other inventory changed
    When <actor> stops warping at another star
    Then every peer sees <actor> not warping
    And no inventory changed
    And every peer sees <actor> where it is
    And no peer logged an error

    Examples:
      | actor    | observer | where           |
      | host     | client A | the home planet |
      | host     | client A | another planet  |
      | client A | host     | the home planet |
      | client A | host     | another planet  |

  # The upgrades are in the research, which the host unlocks; a joiner's mecha takes them from what the host sends.
  @fix:0af62e38
  Scenario: PL04 a new player gets the tech bonuses
    Given a new game with host
    And the mecha upgrades are unlocked
    When client A joins
    Then client A has the mecha upgrades
    And all peers agree
    And no peer logged an error

  @fix:0af62e38
  Scenario: PL04 a rejoining player gets the tech bonuses
    Given a new game with host and client A
    When client A leaves
    And the mecha upgrades are unlocked
    And client A rejoins
    Then client A has the mecha upgrades
    And all peers agree
    And no peer logged an error

  # Each mecha sends its own drones; none may be left out or stay away when two players build at once.
  Scenario: PL05 drones of two players build at once
    Given a new game with host, client A and client B
    And the Tesla tower is unlocked
    And host has 1 Tesla tower
    And client A has 1 Tesla tower
    When host and client A build a Tesla tower at once, 8 m east and 8 m north
    Then all prebuilds are built
    And every mecha has its drones back
    And host used 1 Tesla tower
    And client A used 1 Tesla tower
    And all peers agree
    And no peer logged an error

  # Half of every stack is dropped on death, and respawning costs nothing in multiplayer.
  @fix:68062955
  Scenario Outline: PL07 a player dies and respawns
    Given a new game with host and client A
    And <actor> has 10 Iron ore
    And <observer> is at <where>
    When <actor> dies
    Then every peer sees <actor> dead
    And <actor> lost half of what it carried
    And no other inventory changed
    When <actor> respawns
    Then every peer sees <actor> alive
    And no inventory changed
    And all peers agree
    And no peer logged an error

    Examples:
      | actor    | observer | where           |
      | host     | client A | the home planet |
      | host     | client A | another planet  |
      | client A | host     | the home planet |
      | client A | host     | another planet  |

  # The host keeps each player's inventory and its size; a rejoin gives both back.
  Scenario: PL09 inventory after a rejoin
    Given a new game with host and client A
    And client A has 20 Iron ingots
    When client A leaves
    And client A rejoins
    Then no inventory changed
    And all peers agree
    And no peer logged an error

  # Sandbox tools are in the lobby's settings, the build menu and the tech tree; the ground is shared state.
  @fix:fad25213
  Scenario Outline: PL10 sandbox tools of the host and a client
    Given a new sandbox game with host and client A
    Then every peer has the sandbox tools
    When <actor> unlocks the Mecha Core in the tech tree
    Then the Mecha Core is unlocked for every peer
    When <actor> reforms the planet
    Then all peers agree
    When <actor> reverts the reform of the planet
    Then all peers agree
    And no peer logged an error

    Examples:
      | actor    |
      | host     |
      | client A |

  # What the editor applies is sent to the others and kept on the host for a rejoin.
  @fix:8b80ce79
  Scenario Outline: PL11 mecha appearance reaches the others
    Given a new game with host, client A and client B
    When <actor> applies a new mecha appearance
    Then every peer sees the mecha appearance of <actor>
    And no peer logged an error

    Examples:
      | actor    |
      | host     |
      | client A |

  @fix:8b80ce79
  Scenario: PL11 mecha appearance is kept on a rejoin
    Given a new game with host, client A and client B
    When client A applies a new mecha appearance
    And client A leaves
    And client A rejoins
    Then every peer sees the mecha appearance of client A
    And no peer logged an error
